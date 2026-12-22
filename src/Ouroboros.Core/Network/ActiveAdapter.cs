using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.Win32;

namespace Ouroboros.Core.Network;

/// <summary>The network adapter that carries the internet connection, with its driver and current addresses.</summary>
public sealed record ActiveAdapter(string Id, string Name, string Model, bool Wifi, double LinkMbps, double? MaxMbps, string Provider, string DriverVersion, DateTime? DriverDate,
    string? Router, string[] DnsServers, bool HasIpv6)
{
    public bool MicrosoftDriver => Provider.Contains("Microsoft", StringComparison.OrdinalIgnoreCase);
    public int? DriverAgeYears => DriverDate is { } d ? (int)((DateTime.Now - d).TotalDays / 365.25) : null;

    internal const string NetClass = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e972-e325-11ce-bfc1-08002be10318}";

    public static ActiveAdapter? Find()
    {
        static IPAddress? V4Gateway(NetworkInterface n) => n.GetIPProperties().GatewayAddresses.Select(g => g.Address)
            .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !a.Equals(IPAddress.Any));
        var nic = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) && V4Gateway(n) is not null)
            .OrderBy(n => IsPhysical(n.Id) ? 0 : 1).ThenBy(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? 1 : 0).FirstOrDefault();
        if (nic is null) return null;
        var ip = nic.GetIPProperties();
        using var k = ClassKey(nic.Id);
        return new(nic.Id, nic.Name, nic.Description, nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211, nic.Speed / 1e6, MaxSpeed(k),
            k?.GetValue("ProviderName")?.ToString() ?? "", k?.GetValue("DriverVersion")?.ToString() ?? "",
            DateTime.TryParseExact(k?.GetValue("DriverDate")?.ToString(), "M-d-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null,
            V4Gateway(nic)?.ToString(), ip.DnsAddresses.Where(a => a.AddressFamily == AddressFamily.InterNetwork).Select(a => a.ToString()).ToArray(),
            ip.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetworkV6));
    }

    private static bool IsPhysical(string id) { using var k = ClassKey(id); return k?.GetValue("Characteristics") is int c && (c & 0x4) != 0; }

    internal static RegistryKey? ClassKey(string adapterId)
    {
        using var cls = Registry.LocalMachine.OpenSubKey(NetClass);
        foreach (var sub in cls?.GetSubKeyNames().Where(n => n.Length == 4 && n.All(char.IsDigit)) ?? [])
        {
            var k = cls!.OpenSubKey(sub);
            if (string.Equals(k?.GetValue("NetCfgInstanceId")?.ToString(), adapterId, StringComparison.OrdinalIgnoreCase)) return k;
            k?.Dispose();
        }
        return null;
    }

    /// <summary>Fastest speed the driver offers in the standard *SpeedDuplex list. The value numbers are fixed by Windows; the texts are not.</summary>
    private static double? MaxSpeed(RegistryKey? k)
    {
        using var e = k?.OpenSubKey(@"Ndi\params\*SpeedDuplex\enum");
        return e is null ? null : MaxSpeed(e.GetValueNames());
    }

    public static double? MaxSpeed(IEnumerable<string> values) => values.Select(v => v switch
    {
        "1" or "2" => 10.0, "3" or "4" => 100, "5" or "6" => 1000, "7" => 10000, "2500" => 2500, "5000" => 5000, _ => (double?)null
    }).Max();
}
