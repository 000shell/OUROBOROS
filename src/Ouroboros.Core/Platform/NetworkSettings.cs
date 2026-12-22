using System.Diagnostics;
using System.Management;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Ouroboros.Core.Platform;

/// <summary>
/// Fixed DNS servers of one network adapter. The value is "ipv4,ipv4|ipv6,ipv6" (either side may be empty);
/// null means automatic (the router decides). Written through SetInterfaceDnsSettings, Windows 10 build 19041 or newer.
/// </summary>
internal static class DnsServers
{
    [StructLayout(LayoutKind.Sequential)]
    private struct DNS_INTERFACE_SETTINGS
    {
        public uint Version; public ulong Flags;
        public IntPtr Domain, NameServer, SearchList;
        public uint RegistrationEnabled, RegisterAdapterName, EnableLLMNR, QueryAdapterName;
        public IntPtr ProfileNameServer;
    }
    [DllImport("iphlpapi.dll")] private static extern uint SetInterfaceDnsSettings(Guid adapter, ref DNS_INTERFACE_SETTINGS settings);
    private const ulong Ipv6 = 0x1, NameServerFlag = 0x2;

    private static string Path(string id, bool v6) => $@"SYSTEM\CurrentControlSet\Services\{(v6 ? "Tcpip6" : "Tcpip")}\Parameters\Interfaces\{Guid.Parse(id):B}";

    public static bool Exists(string id) { using var k = Registry.LocalMachine.OpenSubKey(Path(id, false)); return k is not null; }

    private static string ReadOne(string id, bool v6)
    {
        using var k = Registry.LocalMachine.OpenSubKey(Path(id, v6));
        return string.Join(',', (k?.GetValue("NameServer")?.ToString() ?? "").Split([',', ' '], StringSplitOptions.RemoveEmptyEntries));
    }

    public static string? Read(string id)
    {
        string v4 = ReadOne(id, false), v6 = ReadOne(id, true);
        return v4.Length + v6.Length == 0 ? null : $"{v4}|{v6}";
    }

    public static void Write(string id, string value)
    {
        var parts = value.Split('|');
        var v4 = parts[0]; var v6 = parts.Length > 1 ? parts[1] : "";
        Check(v4, AddressFamily.InterNetwork); Check(v6, AddressFamily.InterNetworkV6);
        Set(id, v4, false);
        // Without IPv6 on this adapter there is nothing to clear, and Windows may refuse the call.
        if (v6 != ReadOne(id, true)) Set(id, v6, true);
    }

    private static void Check(string list, AddressFamily family)
    {
        foreach (var s in list.Split(',', StringSplitOptions.RemoveEmptyEntries))
            if (!IPAddress.TryParse(s, out var ip) || ip.AddressFamily != family) throw new ArgumentException($"'{s}' is not a valid DNS server address.");
    }

    private static void Set(string id, string servers, bool v6)
    {
        var text = Marshal.StringToHGlobalUni(servers);
        try
        {
            var s = new DNS_INTERFACE_SETTINGS { Version = 1, Flags = NameServerFlag | (v6 ? Ipv6 : 0), NameServer = text };
            var rc = SetInterfaceDnsSettings(Guid.Parse(id), ref s);
            if (rc != 0) throw new InvalidOperationException($"Windows refused to change the DNS servers (error {rc}).");
        }
        finally { Marshal.FreeHGlobal(text); }
    }
}

/// <summary>TCP receive window auto-tuning of the Internet profile. Read through WMI, because netsh prints it in the language of Windows.</summary>
internal static class TcpSettings
{
    private static readonly string[] Levels = ["Disabled", "HighlyRestricted", "Restricted", "Normal", "Experimental"];

    public static string? Read(string key)
    {
        if (key != "autotuning") throw new ArgumentException($"Unknown TCP setting '{key}'.");
        try
        {
            using var s = new ManagementObjectSearcher(@"root\StandardCimv2", "SELECT AutoTuningLevelLocal FROM MSFT_NetTCPSetting WHERE SettingName='Internet'");
            foreach (var o in s.Get())
                if (o["AutoTuningLevelLocal"] is { } v && Convert.ToInt32(v) is >= 0 and < 5 and var i) return Levels[i];
        }
        catch (ManagementException) { }
        return null;
    }

    public static void Write(string key, string value)
    {
        if (key != "autotuning" || !Levels.Contains(value)) throw new ArgumentException($"Unknown TCP setting '{key}' = '{value}'.");
        using var p = Process.Start(new ProcessStartInfo(System.IO.Path.Combine(Environment.SystemDirectory, "netsh.exe"), $"int tcp set global autotuninglevel={value.ToLowerInvariant()}")
            { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true })!;
        var output = p.StandardOutput.ReadToEnd();
        p.WaitForExit(15000);
        if (p.ExitCode != 0) throw new InvalidOperationException($"netsh failed ({p.ExitCode}): {output.Trim()}");
    }
}
