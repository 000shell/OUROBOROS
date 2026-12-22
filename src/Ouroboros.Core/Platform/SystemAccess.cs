using System.ComponentModel;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using Microsoft.Win32;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.Core.Platform;

/// <summary>Raw registry value as the engine sees it. Kind uses RegistryValueKind names.</summary>
public sealed record RegValue(string Kind, string Data);

/// <summary>Everything the tweak engine touches on the live system. Fakeable for tests.</summary>
public interface ISystemAccess
{
    RegValue? ReadValue(string path, string name);
    void WriteValue(string path, string name, string kind, string data);
    void DeleteValue(string path, string name);
    bool KeyExists(string path);

    /// <summary>Null when the service does not exist on this system.</summary>
    string? GetServiceStartType(string service);
    void SetServiceStartType(string service, string startType);

    /// <summary>Power / NvidiaDrs / Device / Display value. Null = not set (driver default) or device absent.</summary>
    string? GetSetting(ActionType type, string key);
    void SetSetting(ActionType type, string key, string data);
    /// <summary>Return a setting to "not set" (driver default).</summary>
    void ResetSetting(ActionType type, string key);
    bool IsAvailable(ActionType type, string key);
    /// <summary>Push changed input settings to the running session: "mouse", "keyboard", "accessibility".</summary>
    void Refresh(string kind);
    /// <summary>
    /// Waits until Windows has written the changed values to disk. Windows keeps registry writes in memory for a while,
    /// so a power cut right after an undo would bring the changed values back after their originals were forgotten.
    /// </summary>
    void Flush(IEnumerable<string> targets) { }
}

public sealed class LiveSystemAccess : ISystemAccess
{
    public static readonly LiveSystemAccess Instance = new();

    public string? GetSetting(ActionType type, string key) => ExtendedSettings.Get(type, key);
    public void SetSetting(ActionType type, string key, string data) => ExtendedSettings.Set(type, key, data);
    public void ResetSetting(ActionType type, string key) => ExtendedSettings.Reset(type, key);
    public bool IsAvailable(ActionType type, string key) => ExtendedSettings.IsAvailable(type, key);
    public void Refresh(string kind)
    {
        // These calls act on the account OUROBOROS runs as. For another signed-in user the stored value applies at the next sign-in.
        if (SignedInUser.Sid is null) LiveRefresh.Apply(kind);
    }

    public void Flush(IEnumerable<string> targets)
    {
        foreach (var hive in targets.Select(HiveOf).OfType<string>().Distinct())
            try { using var key = Open(hive, false); key?.Flush(); }
            catch (Exception e) when (e is UnauthorizedAccessException or IOException or System.Security.SecurityException) { } // Windows writes it later by itself
    }

    /// <summary>The registry hive file that holds a target; services, power plans and boot settings live in hives too.</summary>
    internal static string? HiveOf(string target) =>
        target.StartsWith(@"HKCU\", StringComparison.OrdinalIgnoreCase) ? @"HKCU\Software"
        : target.StartsWith(@"HKLM\SOFTWARE\", StringComparison.OrdinalIgnoreCase) ? @"HKLM\SOFTWARE"
        : target.StartsWith(@"HKLM\SYSTEM\", StringComparison.OrdinalIgnoreCase) || target.StartsWith("service:") || target.StartsWith("power:") || target.StartsWith("device:") || target.StartsWith("dns:") || target.StartsWith("tcp:") ? @"HKLM\SYSTEM"
        : target.StartsWith("bcd:") ? @"HKLM\BCD00000000"
        : null;

    internal static (RegistryKey Root, string Sub) Split(string path)
    {
        var i = path.IndexOf('\\');
        var hive = i < 0 ? path : path[..i];
        var sub = i < 0 ? "" : path[(i + 1)..];
        RegistryKey root = hive.ToUpperInvariant() switch
        {
            "HKLM" or "HKEY_LOCAL_MACHINE" => Registry.LocalMachine,
            "HKCU" or "HKEY_CURRENT_USER" => Registry.CurrentUser,
            "HKU" or "HKEY_USERS" => Registry.Users,
            "HKCR" or "HKEY_CLASSES_ROOT" => Registry.ClassesRoot,
            _ => throw new ArgumentException($"Unsupported registry hive in '{path}'.")
        };
        if (sub.Contains("..") || sub.StartsWith('\\'))
            throw new ArgumentException($"Invalid registry path '{path}'.");
        return (root, sub);
    }

    // Always the 64-bit view: the app is x64-only (spec 0.2), so this is the native view.
    private static RegistryKey? Open(string path, bool write)
    {
        var (root, sub) = Split(SignedInUser.Redirect(path));
        var baseKey = RegistryKey.OpenBaseKey(
            root == Registry.LocalMachine ? RegistryHive.LocalMachine :
            root == Registry.CurrentUser ? RegistryHive.CurrentUser :
            root == Registry.Users ? RegistryHive.Users : RegistryHive.ClassesRoot, RegistryView.Registry64);
        return write ? baseKey.CreateSubKey(sub, true) : baseKey.OpenSubKey(sub, false);
    }

    public RegValue? ReadValue(string path, string name)
    {
        using var key = Open(path, false);
        if (key is null) return null;
        var v = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        if (v is null) return null;
        var kind = key.GetValueKind(name);
        return new RegValue(kind.ToString(), ToData(v));
    }

    internal static string ToData(object v) => v switch
    {
        int i => unchecked((uint)i).ToString(),
        long l => unchecked((ulong)l).ToString(),
        string s => s,
        string[] a => string.Join('\0', a),
        byte[] b => Convert.ToHexString(b),
        _ => v.ToString() ?? ""
    };

    public void WriteValue(string path, string name, string kind, string data)
    {
        using var key = Open(path, true) ?? throw new InvalidOperationException($"Cannot open {path}");
        var k = Enum.Parse<RegistryValueKind>(kind, true);
        object value = k switch
        {
            RegistryValueKind.DWord => unchecked((int)uint.Parse(data)),
            RegistryValueKind.QWord => unchecked((long)ulong.Parse(data)),
            RegistryValueKind.MultiString => data.Split('\0'),
            RegistryValueKind.Binary or RegistryValueKind.None => Convert.FromHexString(data),
            _ => data
        };
        key.SetValue(name, value, k);
    }

    public void DeleteValue(string path, string name)
    {
        if (!KeyExists(path)) return; // never create a key just to delete from it
        using var key = Open(path, true);
        key?.DeleteValue(name, false);
    }

    public bool KeyExists(string path)
    {
        using var key = Open(path, false);
        return key is not null;
    }

    public string? GetServiceStartType(string service)
    {
        using var key = Open($@"HKLM\SYSTEM\CurrentControlSet\Services\{service}", false);
        if (key?.GetValue("Start") is not int start) return null;
        var delayed = key.GetValue("DelayedAutostart") is int d && d == 1;
        return start switch
        {
            0 => "Boot",
            1 => "System",
            2 => delayed ? "AutomaticDelayed" : "Automatic",
            3 => "Manual",
            4 => "Disabled",
            _ => start.ToString()
        };
    }

    public void SetServiceStartType(string service, string startType)
    {
        uint type = startType switch
        {
            "Boot" => 0, "System" => 1, "Automatic" or "AutomaticDelayed" => 2, "Manual" => 3, "Disabled" => 4,
            _ => throw new ArgumentException($"Unknown start type {startType}")
        };
        IntPtr scm = OpenSCManager(null, null, 0x0001 /*SC_MANAGER_CONNECT*/);
        if (scm == IntPtr.Zero) throw new Win32Exception();
        try
        {
            IntPtr svc = OpenService(scm, service, 0x0002 /*SERVICE_CHANGE_CONFIG*/);
            if (svc == IntPtr.Zero) throw new Win32Exception();
            try
            {
                const uint NoChange = 0xFFFFFFFF;
                if (!ChangeServiceConfig(svc, NoChange, type, NoChange, null, null, IntPtr.Zero, null, null, null, null))
                    throw new Win32Exception();
                if (type == 2)
                {
                    var info = new SERVICE_DELAYED_AUTO_START_INFO { fDelayedAutostart = startType == "AutomaticDelayed" };
                    if (!ChangeServiceConfig2(svc, 3 /*SERVICE_CONFIG_DELAYED_AUTO_START_INFO*/, ref info))
                        throw new Win32Exception();
                }
            }
            finally { CloseServiceHandle(svc); }
        }
        finally { CloseServiceHandle(scm); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SERVICE_DELAYED_AUTO_START_INFO { [MarshalAs(UnmanagedType.Bool)] public bool fDelayedAutostart; }

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr OpenSCManager(string? machine, string? db, uint access);
    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr OpenService(IntPtr scm, string name, uint access);
    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool ChangeServiceConfig(IntPtr svc, uint type, uint start, uint error, string? bin,
        string? group, IntPtr tag, string? deps, string? user, string? pwd, string? display);
    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool ChangeServiceConfig2(IntPtr svc, uint level, ref SERVICE_DELAYED_AUTO_START_INFO info);
    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool CloseServiceHandle(IntPtr h);
}

/// <summary>
/// The person in front of the PC when OUROBOROS runs as somebody else: a standard account that typed an
/// administrator's password. Per-user settings (HKCU) then belong in that person's registry, not the administrator's.
/// </summary>
public static class SignedInUser
{
    [DllImport("wtsapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool WTSQuerySessionInformationW(IntPtr server, int session, int info, out IntPtr buffer, out int bytes);
    [DllImport("wtsapi32.dll")] private static extern void WTSFreeMemory(IntPtr p);

    private static string? _name, _sid;
    private static bool _read;

    /// <summary>Account name, or null when OUROBOROS runs as the signed-in user.</summary>
    public static string? Name { get { Read(); return _name; } }
    /// <summary>SID whose loaded registry receives HKCU settings, or null when no redirection is needed or possible.</summary>
    public static string? Sid { get { Read(); return _sid; } }

    private static void Read()
    {
        if (_read) return;
        _read = true;
        var user = Session(5 /*WTSUserName*/);
        if (string.IsNullOrEmpty(user)) return;
        var domain = Session(7 /*WTSDomainName*/);
        string? sid = null;
        try { sid = new System.Security.Principal.NTAccount(string.IsNullOrEmpty(domain) ? user : $@"{domain}\{user}").Translate(typeof(System.Security.Principal.SecurityIdentifier)).Value; }
        catch (Exception e) when (e is System.Security.Principal.IdentityNotMappedException or SystemException) { }
        using var me = System.Security.Principal.WindowsIdentity.GetCurrent();
        if (sid is null) { if (!user.Equals(Environment.UserName, StringComparison.OrdinalIgnoreCase)) _name = user; return; }
        if (sid == me.User?.Value) return;
        _name = user;
        using var hive = Registry.Users.OpenSubKey(sid); // loaded while the person is signed in; readable only when elevated
        if (hive is not null) _sid = sid;
    }

    private static string? Session(int info)
    {
        if (!WTSQuerySessionInformationW(IntPtr.Zero, -1, info, out var p, out _)) return null;
        try { return Marshal.PtrToStringUni(p); }
        finally { WTSFreeMemory(p); }
    }

    /// <summary>HKCU paths of the signed-in user, as OUROBOROS must open them.</summary>
    public static string Redirect(string path) => Redirect(path, Sid);

    internal static string Redirect(string path, string? sid) =>
        sid is not null && path.StartsWith(@"HKCU\", StringComparison.OrdinalIgnoreCase) ? $@"HKU\{sid}\{path[5..]}" : path;
}

public static class Elevation
{
    public static bool IsElevated
    {
        get
        {
            using var id = System.Security.Principal.WindowsIdentity.GetCurrent();
            return new System.Security.Principal.WindowsPrincipal(id)
                .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }
    }

    /// <summary>Spec 0.2: x64 Windows only. ARM64 and 32-bit get "Unsupported".</summary>
    public static bool IsSupportedPlatform =>
        RuntimeInformation.OSArchitecture == Architecture.X64 && Environment.OSVersion.Version.Major >= 10;
}
