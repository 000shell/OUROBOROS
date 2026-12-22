using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.Core.Platform;

/// <summary>Power plan settings on the active scheme through powrprof.dll (the API behind powercfg).</summary>
internal static class PowerSettings
{
    [DllImport("powrprof.dll")] private static extern uint PowerGetActiveScheme(IntPtr root, out IntPtr scheme);
    [DllImport("powrprof.dll")] private static extern uint PowerSetActiveScheme(IntPtr root, ref Guid scheme);
    [DllImport("powrprof.dll")] private static extern uint PowerReadACValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, out uint value);
    [DllImport("powrprof.dll")] private static extern uint PowerReadDCValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, out uint value);
    [DllImport("powrprof.dll")] private static extern uint PowerWriteACValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, uint value);
    [DllImport("powrprof.dll")] private static extern uint PowerWriteDCValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, uint value);
    [DllImport("kernel32.dll")] private static extern IntPtr LocalFree(IntPtr p);

    public static Guid ActiveScheme()
    {
        if (PowerGetActiveScheme(IntPtr.Zero, out var p) != 0) throw new InvalidOperationException("Cannot read the active power plan.");
        try { return Marshal.PtrToStructure<Guid>(p); } finally { LocalFree(p); }
    }

    private static (Guid Sub, Guid Setting, bool Ac) Parse(string key)
    {
        var parts = key.Split('/');
        if (parts.Length != 3 || parts[2] is not ("ac" or "dc")) throw new ArgumentException($"Bad power key '{key}'.");
        return (Guid.Parse(parts[0]), Guid.Parse(parts[1]), parts[2] == "ac");
    }

    public static uint? Read(string key)
    {
        var (sub, setting, ac) = Parse(key);
        var scheme = ActiveScheme();
        var rc = ac ? PowerReadACValueIndex(IntPtr.Zero, ref scheme, ref sub, ref setting, out var v)
                    : PowerReadDCValueIndex(IntPtr.Zero, ref scheme, ref sub, ref setting, out v);
        return rc == 0 ? v : null;
    }

    public static void Write(string key, uint value)
    {
        var (sub, setting, ac) = Parse(key);
        var scheme = ActiveScheme();
        var rc = ac ? PowerWriteACValueIndex(IntPtr.Zero, ref scheme, ref sub, ref setting, value)
                    : PowerWriteDCValueIndex(IntPtr.Zero, ref scheme, ref sub, ref setting, value);
        if (rc != 0) throw new InvalidOperationException($"Power setting write failed (error {rc}).");
        PowerSetActiveScheme(IntPtr.Zero, ref scheme); // re-activate so the new value takes effect now
    }
}

/// <summary>
/// NVIDIA driver settings (the global profile used by NVIDIA Control Panel) through NVAPI DRS. nvapi64.dll is a
/// user-mode library installed with the NVIDIA driver; no kernel driver is loaded by OUROBOROS.
/// Function and setting IDs come from the open NVAPI SDK (github.com/NVIDIA/nvapi, MIT).
/// </summary>
internal static class NvidiaDrs
{
    // sizeof(NVDRS_SETTING_V1): 12328 in current SDK headers (unions gained a 64-bit member, 8-byte aligned);
    // older drivers only accept the original 12320-byte layout and return NVAPI_INCOMPATIBLE_STRUCT_VERSION (-9).
    private static readonly (int Size, int OffCurrent)[] Layouts = [(12328, 8224), (12320, 8220)];
    private static int _layout;
    private const int OffId = 4100, OffType = 4104, OffPredef = 4112, IncompatibleVersion = -9;
    private static int SettingSize => Layouts[_layout].Size;
    private static int OffCurrent => Layouts[_layout].OffCurrent;
    private static uint SettingVersion => (uint)SettingSize | (1u << 16);

    /// <summary>Runs an NVAPI call with the newest struct layout the driver accepts.</summary>
    private static int WithLayout(Func<byte[], int> call, out byte[] buf)
    {
        while (true)
        {
            buf = new byte[SettingSize];
            BitConverter.TryWriteBytes(buf.AsSpan(0), SettingVersion);
            var rc = call(buf);
            if (rc != IncompatibleVersion || _layout == Layouts.Length - 1) return rc;
            _layout++;
        }
    }
    private const int SettingNotFound = -160;

    [DllImport("nvapi64.dll", EntryPoint = "nvapi_QueryInterface", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr QueryInterface(uint id);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int InitFn();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int SessionFn(out IntPtr session);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int SessionOpFn(IntPtr session);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int ProfileFn(IntPtr session, out IntPtr profile);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int GetSettingFn(IntPtr session, IntPtr profile, uint id, byte[] setting);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int SetSettingFn(IntPtr session, IntPtr profile, byte[] setting);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int DeleteSettingFn(IntPtr session, IntPtr profile, uint id);

    private static T Fn<T>(uint id) where T : Delegate
    {
        var p = QueryInterface(id);
        if (p == IntPtr.Zero) throw new InvalidOperationException($"NVAPI function 0x{id:X8} is not available in this driver.");
        return Marshal.GetDelegateForFunctionPointer<T>(p);
    }

    private static bool? _available;
    public static bool Available
    {
        get
        {
            if (_available is bool b) return b;
            try { _available = Fn<InitFn>(0x0150E828)() == 0; }
            catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or InvalidOperationException or BadImageFormatException) { _available = false; }
            return _available.Value;
        }
    }

    private static void Check(int rc, string what) { if (rc != 0) throw new InvalidOperationException($"NVAPI {what} failed ({rc})."); }

    private static TResult WithProfile<TResult>(Func<IntPtr, IntPtr, TResult> body, bool save)
    {
        if (!Available) throw new InvalidOperationException("NVIDIA driver API (NVAPI) is not available.");
        Check(Fn<SessionFn>(0x0694D52E)(out var session), "CreateSession");
        try
        {
            Check(Fn<SessionOpFn>(0x375DBD6B)(session), "LoadSettings");
            Check(Fn<ProfileFn>(0x617BFF9F)(session, out var profile), "GetCurrentGlobalProfile");
            var result = body(session, profile);
            if (save) Check(Fn<SessionOpFn>(0xFCBC7E14)(session), "SaveSettings");
            return result;
        }
        finally { Fn<SessionOpFn>(0xDAD9CFF8)(session); }
    }

    // Each driver session reloads the whole settings database (~400 ms), and pages read these settings often.
    // shortcut: changes made in the NVIDIA Control Panel while OUROBOROS is open show up after a restart of the app.
    private static readonly Dictionary<uint, uint?> Cache = [];

    /// <summary>User-set DWORD value, or null when the global profile uses the driver default.</summary>
    public static uint? Read(uint id)
    {
        lock (Cache)
        {
            if (Cache.TryGetValue(id, out var v)) return v;
            return Cache[id] = ReadDriver(id);
        }
    }

    private static uint? ReadDriver(uint id) => WithProfile((s, p) =>
    {
        var rc = WithLayout(b => Fn<GetSettingFn>(0x73BF8338)(s, p, id, b), out var buf);
        if (rc == SettingNotFound) return (uint?)null;
        Check(rc, "GetSetting");
        var predefined = BitConverter.ToUInt32(buf, OffPredef) != 0;
        return predefined ? null : BitConverter.ToUInt32(buf, OffCurrent);
    }, save: false);

    public static void Write(uint id, uint value)
    {
        lock (Cache) Cache.Remove(id);
        WriteDriver(id, value);
    }

    public static void Reset(uint id)
    {
        lock (Cache) Cache.Remove(id);
        ResetDriver(id);
    }

    private static void WriteDriver(uint id, uint value) => WithProfile((s, p) =>
    {
        Check(WithLayout(b =>
        {
            BitConverter.TryWriteBytes(b.AsSpan(OffId), id);
            BitConverter.TryWriteBytes(b.AsSpan(OffType), 0u); // NVDRS_DWORD_TYPE
            BitConverter.TryWriteBytes(b.AsSpan(OffCurrent), value);
            return Fn<SetSettingFn>(0x577DD202)(s, p, b);
        }, out _), "SetSetting");
        return 0;
    }, save: true);

    private static void ResetDriver(uint id) => WithProfile((s, p) =>
    {
        var rc = Fn<DeleteSettingFn>(0xE4A26362)(s, p, id);
        if (rc != 0 && rc != SettingNotFound) Check(rc, "DeleteProfileSetting");
        return 0;
    }, save: true);

    public static uint ParseId(string key) =>
        key.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? Convert.ToUInt32(key[2..], 16) : uint.Parse(key);
}

/// <summary>Enable/disable PnP devices (Wi-Fi, Bluetooth adapters). Status via cfgmgr32, changes via pnputil.</summary>
internal static class Devices
{
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] private static extern int CM_Locate_DevNodeW(out uint devInst, string id, uint flags);
    [DllImport("cfgmgr32.dll")] private static extern int CM_Get_DevNode_Status(out uint status, out uint problem, uint devInst, uint flags);
    private const uint ProblemDisabled = 22;

    [StructLayout(LayoutKind.Sequential)]
    private struct DEVPROPKEY { public Guid fmtid; public uint pid; }
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Get_DevNode_PropertyW(uint devInst, ref DEVPROPKEY key, out uint type, byte[]? buffer, ref uint size, uint flags);

    /// <summary>The product name the device itself reports over USB (DEVPKEY_Device_BusReportedDeviceDesc), or null.</summary>
    public static string? BusReportedName(string instanceId)
    {
        if (CM_Locate_DevNodeW(out var dev, instanceId, 0) != 0) return null;
        var key = new DEVPROPKEY { fmtid = new Guid("540b947e-8b40-45bc-a8a2-6a0b894cbda2"), pid = 4 };
        uint size = 0;
        CM_Get_DevNode_PropertyW(dev, ref key, out _, null, ref size, 0);
        if (size < 4 || size > 4096) return null;
        var buf = new byte[size];
        if (CM_Get_DevNode_PropertyW(dev, ref key, out var type, buf, ref size, 0) != 0 || type != 0x12) return null; // DEVPROP_TYPE_STRING
        return System.Text.Encoding.Unicode.GetString(buf, 0, (int)size).TrimEnd('\0');
    }

    public static string? State(string instanceId)
    {
        if (CM_Locate_DevNodeW(out var dev, instanceId, 0) != 0) return null; // not present
        if (CM_Get_DevNode_Status(out _, out var problem, dev, 0) != 0) return "Enabled";
        return problem == ProblemDisabled ? "Disabled" : "Enabled";
    }

    public static void Set(string instanceId, bool enable)
    {
        var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "pnputil.exe"),
            $"{(enable ? "/enable-device" : "/disable-device")} \"{instanceId}\"")
        { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true };
        using var p = Process.Start(psi)!;
        var output = p.StandardOutput.ReadToEnd();
        p.WaitForExit(30000);
        if (p.ExitCode is not (0 or 3010)) throw new InvalidOperationException($"pnputil failed ({p.ExitCode}): {output.Trim()}");
    }
}

/// <summary>Refresh rate of a display output through ChangeDisplaySettingsEx.</summary>
internal static class DisplayModes
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public int dmFields, dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
        public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern bool EnumDisplaySettings(string name, int mode, ref DEVMODE dm);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int ChangeDisplaySettingsEx(string name, ref DEVMODE dm, IntPtr hwnd, uint flags, IntPtr param);

    public static int? Current(string device)
    {
        var dm = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
        return EnumDisplaySettings(device, -1, ref dm) ? dm.dmDisplayFrequency : null;
    }

    public static void Set(string device, int hz)
    {
        var dm = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
        if (!EnumDisplaySettings(device, -1, ref dm)) throw new InvalidOperationException($"Display {device} not found.");
        dm.dmDisplayFrequency = hz;
        dm.dmFields = 0x400000; // DM_DISPLAYFREQUENCY
        var rc = ChangeDisplaySettingsEx(device, ref dm, IntPtr.Zero, 0x1 /*CDS_UPDATEREGISTRY*/, IntPtr.Zero);
        if (rc != 0) throw new InvalidOperationException($"The display refused {hz} Hz (code {rc}).");
    }
}

/// <summary>Pushes registry input settings into the running session with SystemParametersInfo.</summary>
internal static class LiveRefresh
{
    [DllImport("user32.dll", SetLastError = true)] private static extern bool SystemParametersInfo(uint action, uint uiParam, int[] pv, uint winIni);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool SystemParametersInfo(uint action, uint uiParam, IntPtr pv, uint winIni);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool SystemParametersInfo(uint action, uint uiParam, ref FILTERKEYS pv, uint winIni);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool SystemParametersInfo(uint action, uint uiParam, ref FLAGSONLY pv, uint winIni);

    [StructLayout(LayoutKind.Sequential)] private struct FILTERKEYS { public uint cbSize, dwFlags, iWaitMSec, iDelayMSec, iRepeatMSec, iBounceMSec; }
    [StructLayout(LayoutKind.Sequential)] private struct FLAGSONLY { public uint cbSize, dwFlags; }
    private const uint SendChange = 0x2;

    private static int I(string key, string name, int fallback) =>
        int.TryParse(Registry.GetValue(@"HKEY_CURRENT_USER\" + key, name, null)?.ToString(), out var v) ? v : fallback;

    public static void Apply(string kind)
    {
        switch (kind)
        {
            case "mouse":
                SystemParametersInfo(0x0004 /*SPI_SETMOUSE*/, 0, [I(@"Control Panel\Mouse", "MouseThreshold1", 6), I(@"Control Panel\Mouse", "MouseThreshold2", 10), I(@"Control Panel\Mouse", "MouseSpeed", 1)], SendChange);
                SystemParametersInfo(0x0071 /*SPI_SETMOUSESPEED*/, 0, (IntPtr)I(@"Control Panel\Mouse", "MouseSensitivity", 10), SendChange);
                break;
            case "keyboard":
                SystemParametersInfo(0x0017 /*SPI_SETKEYBOARDDELAY*/, (uint)I(@"Control Panel\Keyboard", "KeyboardDelay", 1), IntPtr.Zero, SendChange);
                SystemParametersInfo(0x000B /*SPI_SETKEYBOARDSPEED*/, (uint)I(@"Control Panel\Keyboard", "KeyboardSpeed", 31), IntPtr.Zero, SendChange);
                break;
            case "accessibility":
                const string acc = @"Control Panel\Accessibility\";
                var fk = new FILTERKEYS
                {
                    cbSize = (uint)Marshal.SizeOf<FILTERKEYS>(), dwFlags = (uint)I(acc + "Keyboard Response", "Flags", 126),
                    iWaitMSec = (uint)I(acc + "Keyboard Response", "DelayBeforeAcceptance", 1000), iDelayMSec = (uint)I(acc + "Keyboard Response", "AutoRepeatDelay", 1000),
                    iRepeatMSec = (uint)I(acc + "Keyboard Response", "AutoRepeatRate", 500), iBounceMSec = (uint)I(acc + "Keyboard Response", "BounceTime", 0)
                };
                SystemParametersInfo(0x0033 /*SPI_SETFILTERKEYS*/, fk.cbSize, ref fk, SendChange);
                var sk = new FLAGSONLY { cbSize = 8, dwFlags = (uint)I(acc + "StickyKeys", "Flags", 510) };
                SystemParametersInfo(0x003B /*SPI_SETSTICKYKEYS*/, 8, ref sk, SendChange);
                var tk = new FLAGSONLY { cbSize = 8, dwFlags = (uint)I(acc + "ToggleKeys", "Flags", 62) };
                SystemParametersInfo(0x0035 /*SPI_SETTOGGLEKEYS*/, 8, ref tk, SendChange);
                break;
        }
    }
}

/// <summary>
/// Boot configuration ({current} entry) through bcdedit. Only element names that bcdedit prints as plain
/// "name value" lines are supported (disabledynamictick, useplatformtick, tscsyncpolicy, ...).
/// </summary>
public static class BootConfig
{
    private static string Run(string args)
    {
        using var p = Process.Start(new ProcessStartInfo("bcdedit.exe", args) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true })!;
        var output = p.StandardOutput.ReadToEnd();
        p.WaitForExit(15000);
        if (p.ExitCode != 0) throw new InvalidOperationException($"bcdedit {args} failed: {output.Trim()} {p.StandardError.ReadToEnd().Trim()}");
        return output;
    }

    // bcdedit is a separate process (~150 ms); pages check boot tweaks often, so the listing is read once and reused.
    private static string? _listing;

    /// <summary>The element value, or null when it is not set on the current boot entry.</summary>
    public static string? Read(string element)
    {
        _listing ??= Run("/enum {current}");
        foreach (var line in _listing.Split('\n'))
        {
            var parts = line.Trim().Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 2 && parts[0].Equals(element, StringComparison.OrdinalIgnoreCase)) return Canonical(parts[1].Trim());
        }
        return null;
    }

    /// <summary>bcdedit can print booleans in the language of Windows; OUROBOROS always compares and stores Yes / No.</summary>
    public static string Canonical(string value) => value.ToLowerInvariant() switch
    {
        "yes" or "sim" or "sí" or "si" or "oui" or "ja" or "sì" or "tak" or "да" or "はい" or "是" or "예" or "evet" => "Yes",
        "no" or "não" or "nao" or "non" or "nein" or "nee" or "nie" or "нет" or "いいえ" or "否" or "아니요" or "hayır" => "No",
        _ => value
    };

    public static void Write(string element, string value) { _listing = null; Run($"/set {{current}} {element} {value}"); }
    /// <summary>Does nothing when the element is already absent (bcdedit reports that as an error, and an undo would never finish).</summary>
    public static void Delete(string element)
    {
        _listing = null;
        if (Read(element) is null) return;
        _listing = null;
        Run($"/deletevalue {{current}} {element}");
    }
}

/// <summary>Routes the generic setting calls of <see cref="ISystemAccess"/> to the right subsystem.</summary>
internal static class ExtendedSettings
{
    public static string? Get(ActionType type, string key) => type switch
    {
        ActionType.Power => PowerSettings.Read(key)?.ToString(),
        ActionType.NvidiaDrs => NvidiaDrs.Read(NvidiaDrs.ParseId(key))?.ToString(),
        ActionType.Device => Devices.State(key),
        ActionType.Display => DisplayModes.Current(key)?.ToString(),
        ActionType.Bcd => BootConfig.Read(key),
        ActionType.Dns => DnsServers.Read(key),
        ActionType.Tcp => TcpSettings.Read(key),
        _ => throw new ArgumentException($"{type} is not an extended setting.")
    };

    public static void Set(ActionType type, string key, string data)
    {
        switch (type)
        {
            case ActionType.Power: PowerSettings.Write(key, uint.Parse(data)); break;
            case ActionType.NvidiaDrs: NvidiaDrs.Write(NvidiaDrs.ParseId(key), uint.Parse(data)); break;
            case ActionType.Device: Devices.Set(key, data == "Enabled"); break;
            case ActionType.Display: DisplayModes.Set(key, int.Parse(data)); break;
            case ActionType.Bcd: BootConfig.Write(key, data); break;
            case ActionType.Dns: DnsServers.Write(key, data); break;
            case ActionType.Tcp: TcpSettings.Write(key, data); break;
            default: throw new ArgumentException($"{type} is not an extended setting.");
        }
    }

    public static void Reset(ActionType type, string key)
    {
        if (type == ActionType.NvidiaDrs) NvidiaDrs.Reset(NvidiaDrs.ParseId(key));
        if (type == ActionType.Bcd) BootConfig.Delete(key);
        if (type == ActionType.Dns) DnsServers.Write(key, "|"); // automatic again
        // Power, Device and Display always have a value; "not set" does not occur for them.
    }

    public static bool IsAvailable(ActionType type, string key)
    {
        try
        {
            return type switch
            {
                ActionType.NvidiaDrs => NvidiaDrs.Available,
                ActionType.Power => PowerSettings.Read(key) is not null,
                ActionType.Device => Devices.State(key) is not null,
                ActionType.Display => DisplayModes.Current(key) is not null,
                ActionType.Bcd => File.Exists(Path.Combine(Environment.SystemDirectory, "bcdedit.exe")),
                ActionType.Dns => Environment.OSVersion.Version.Build >= 19041 && DnsServers.Exists(key),
                ActionType.Tcp => TcpSettings.Read(key) is not null,
                _ => true
            };
        }
        catch { return false; }
    }
}
