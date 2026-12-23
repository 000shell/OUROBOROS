using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using Microsoft.Win32;

namespace Ouroboros.Core.Detection;

public sealed record InfoItem(string Label, string Value);
public sealed record InfoSection(string Title, List<InfoItem> Items);

public sealed record GpuInfo(string Name, string Vendor, string DriverVersion, string VendorDriverVersion, ulong VramBytes, string PnpId);
public sealed record NetAdapterInfo(string Name, string Description, string Kind, bool Up, long SpeedBps);

/// <summary>
/// Hardware facts used for compatibility decisions. Deliberately contains no serial numbers, MAC addresses,
/// UUIDs or user names (spec 0.12: never collect identifying data we would have to sanitize later).
/// </summary>
public sealed class HardwareProfile
{
    public string CpuName { get; set; } = "Not detected";
    public string CpuVendor { get; set; } = "Unknown"; // Intel / AMD / Unknown
    public int Cores { get; set; }
    public int Threads { get; set; }
    public List<GpuInfo> Gpus { get; set; } = [];
    public string BoardVendor { get; set; } = "Not detected";
    public string BoardModel { get; set; } = "Not detected";
    public string BiosVersion { get; set; } = "Not detected";
    public ulong RamBytes { get; set; }
    /// <summary>As the firmware reports them; 0 when it does not.</summary>
    public int MemorySticks { get; set; }
    public List<NetAdapterInfo> Network { get; set; } = [];
    public int OsBuild { get; set; }
    /// <summary>Laptop, tablet or convertible: battery time matters.</summary>
    public bool IsLaptop { get; set; }
    public List<InfoSection> Sections { get; set; } = [];

    public IEnumerable<string> GpuVendors => Gpus.Select(g => g.Vendor).Distinct();
    public bool WiredActive => Network.Any(n => n.Kind == "Ethernet" && n.Up);
    public bool WirelessActive => Network.Any(n => n.Kind == "Wi-Fi" && n.Up);
}

public static class HardwareDetector
{
    public static HardwareProfile Detect()
    {
        var p = new HardwareProfile { OsBuild = Environment.OSVersion.Version.Build };
        p.IsLaptop = DetectLaptop();
        Try(() => p.Sections.Add(Cpu(p)), p, "Processor");
        Try(() => p.Sections.Add(Gpu(p)), p, "Graphics");
        Try(() => p.Sections.Add(Board(p)), p, "Motherboard and firmware");
        Try(() => p.Sections.Add(Memory(p)), p, "Memory");
        Try(() => p.Sections.Add(Storage()), p, "Storage");
        Try(() => p.Sections.Add(Displays()), p, "Displays");
        Try(() => p.Sections.Add(Input()), p, "Mouse and keyboard");
        Try(() => p.Sections.Add(Net(p)), p, "Network");
        return p;
    }

    private static void Try(Action a, HardwareProfile p, string title)
    {
        try { a(); }
        catch (Exception e) { p.Sections.Add(new(title, [new("Detection failed", e.Message)])); }
    }

    private static IEnumerable<ManagementBaseObject> Query(string wql, string scope = @"root\cimv2")
    {
        using var s = new ManagementObjectSearcher(scope, wql);
        foreach (var o in s.Get()) yield return o;
    }

    /// <summary>Monitor data is missing on virtual machines, remote sessions and some laptops: that is not an error.</summary>
    private static List<ManagementBaseObject> TryQuery(string wql, string scope)
    {
        try { return Query(wql, scope).ToList(); }
        catch (Exception e) when (e is ManagementException or COMException or UnauthorizedAccessException) { return []; }
    }

    /// <summary>
    /// SMBIOS enclosure types and the system type the maker declared. A battery alone proves nothing: Windows also
    /// lists the battery of a UPS connected to a desktop.
    /// </summary>
    internal static bool IsLaptopType(IEnumerable<ushort> chassis, int systemType) =>
        systemType == 2 /*Mobile*/ || chassis.Any(c => c is 8 or 9 or 10 or 14 or 30 or 31 or 32);

    private static bool DetectLaptop()
    {
        const string cim = @"root\cimv2";
        var chassis = TryQuery("SELECT ChassisTypes FROM Win32_SystemEnclosure", cim).SelectMany(o => o["ChassisTypes"] as ushort[] ?? []).ToList();
        var type = TryQuery("SELECT PCSystemType FROM Win32_ComputerSystem", cim).Select(o => Convert.ToInt32(o["PCSystemType"] ?? 0)).FirstOrDefault();
        return IsLaptopType(chassis, type);
    }

    private static string S(ManagementBaseObject o, string prop) => (o[prop]?.ToString() ?? "").Trim();

    public static string VendorFromPci(string pnp, string fallbackName)
    {
        var u = pnp.ToUpperInvariant();
        if (u.Contains("VEN_10DE")) return "NVIDIA";
        if (u.Contains("VEN_1002") || u.Contains("VEN_1022")) return "AMD";
        if (u.Contains("VEN_8086")) return "Intel";
        var n = fallbackName.ToUpperInvariant();
        if (n.Contains("NVIDIA") || n.Contains("GEFORCE")) return "NVIDIA";
        if (n.Contains("RADEON") || n.Contains("AMD")) return "AMD";
        if (n.Contains("INTEL") || n.Contains(" ARC")) return "Intel";
        return "Other";
    }

    /// <summary>NVIDIA's public version from the Windows driver version: 32.0.16.2147 -> 621.47.</summary>
    public static string NvidiaVersion(string winVersion)
    {
        var digits = new string(winVersion.Where(char.IsDigit).ToArray());
        if (digits.Length < 5) return winVersion;
        var last5 = digits[^5..];
        return $"{int.Parse(last5[..3])}.{last5[3..]}";
    }

    private static InfoSection Cpu(HardwareProfile p)
    {
        var items = new List<InfoItem>();
        foreach (var o in Query("SELECT Name,Manufacturer,NumberOfCores,NumberOfLogicalProcessors,MaxClockSpeed,L2CacheSize,L3CacheSize,VirtualizationFirmwareEnabled FROM Win32_Processor"))
        {
            p.CpuName = S(o, "Name");
            var m = S(o, "Manufacturer");
            p.CpuVendor = m.Contains("Intel", StringComparison.OrdinalIgnoreCase) ? "Intel"
                : m.Contains("AMD", StringComparison.OrdinalIgnoreCase) ? "AMD" : "Unknown";
            p.Cores = Convert.ToInt32(o["NumberOfCores"] ?? 0);
            p.Threads = Convert.ToInt32(o["NumberOfLogicalProcessors"] ?? 0);
            items.Add(new("Model", p.CpuName));
            items.Add(new("Manufacturer", p.CpuVendor));
            items.Add(new("Architecture", RuntimeInformation.OSArchitecture.ToString()));
            items.Add(new("Cores / threads", $"{p.Cores} / {p.Threads}"));
            items.Add(new("SMT / Hyper-Threading", p.Threads > p.Cores ? "Active" : "Not active (or not supported)"));
            items.Add(new("Base clock (reported)", $"{S(o, "MaxClockSpeed")} MHz"));
            if (S(o, "L2CacheSize") is { Length: > 0 }) items.Add(new("L2 / L3 cache", $"{S(o, "L2CacheSize")} KB / {S(o, "L3CacheSize")} KB"));
            items.Add(new("Virtualization in firmware", S(o, "VirtualizationFirmwareEnabled") switch
            { "True" => "Enabled", "False" => "Disabled", _ => "Not reported" }));
            break;
        }
        var isa = new List<string>();
        if (Sse42.IsSupported) isa.Add("SSE4.2");
        if (Avx.IsSupported) isa.Add("AVX");
        if (Avx2.IsSupported) isa.Add("AVX2");
        if (Fma.IsSupported) isa.Add("FMA3");
        if (Avx512F.IsSupported) isa.Add("AVX-512F");
        if (Aes.IsSupported) isa.Add("AES-NI");
        if (Bmi2.IsSupported) isa.Add("BMI2");
        items.Add(new("Instruction sets", isa.Count > 0 ? string.Join(", ", isa) : "Baseline x64"));
        return new("Processor", items);
    }

    private static ulong VramFromRegistry(string driverKey)
    {
        // Win32_VideoController.AdapterRAM is a 32-bit field and caps at 4 GB; the driver key has the real size.
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Control\Class\{driverKey}");
            return k?.GetValue("HardwareInformation.qwMemorySize") switch
            {
                long l => (ulong)l,
                byte[] b when b.Length >= 8 => BitConverter.ToUInt64(b),
                byte[] b when b.Length >= 4 => BitConverter.ToUInt32(b),
                _ => 0
            };
        }
        catch { return 0; }
    }

    private static InfoSection Gpu(HardwareProfile p)
    {
        var items = new List<InfoItem>();
        foreach (var o in Query("SELECT Name,DriverVersion,AdapterRAM,PNPDeviceID,VideoProcessor FROM Win32_VideoController"))
        {
            var name = S(o, "Name");
            var pnp = S(o, "PNPDeviceID");
            if (!pnp.StartsWith("PCI", StringComparison.OrdinalIgnoreCase)) continue; // skip virtual/remote adapters
            var vendor = VendorFromPci(pnp, name);
            var drv = S(o, "DriverVersion");
            var dk = Registry.GetValue($@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Enum\{pnp}", "Driver", null) as string;
            var vram = dk is not null ? VramFromRegistry(dk) : 0;
            if (vram == 0 && o["AdapterRAM"] is uint ar) vram = ar;
            var vdrv = vendor == "NVIDIA" ? NvidiaVersion(drv) : drv;
            p.Gpus.Add(new(name, vendor, drv, vdrv, vram, pnp));
            items.Add(new(name, $"{vendor} · driver {vdrv}" + (vendor == "NVIDIA" ? $" ({drv})" : "") + $" · {vram / 1048576} MB VRAM"));
        }
        if (p.Gpus.Count == 0) items.Add(new("GPU", "Not detected"));
        var integrated = p.Gpus.Any(g => g.Vendor == "Intel") || p.Gpus.Count(g => g.Vendor == "AMD") > 1;
        if (p.Gpus.Count > 1) items.Add(new("Configuration", integrated ? "Hybrid graphics (integrated + discrete)" : "Multiple GPUs"));
        items.Add(new("Graphics APIs", "DirectX 12 / Vulkan / OpenGL availability depends on the driver; DirectX 11+ is present on all supported Windows builds"));
        var hags = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", null);
        items.Add(new("Hardware-accelerated GPU scheduling", hags switch { 2 => "On", 1 => "Off", _ => "Default (not set)" }));
        return new("Graphics", items);
    }

    private static InfoSection Board(HardwareProfile p)
    {
        var items = new List<InfoItem>();
        foreach (var o in Query("SELECT Manufacturer,Product FROM Win32_BaseBoard"))
        {
            p.BoardVendor = S(o, "Manufacturer");
            p.BoardModel = S(o, "Product");
        }
        foreach (var o in Query("SELECT Manufacturer,Model FROM Win32_ComputerSystem"))
            items.Add(new("System", $"{S(o, "Manufacturer")} {S(o, "Model")}"));
        items.Add(new("Motherboard", $"{p.BoardVendor} {p.BoardModel}"));
        foreach (var o in Query("SELECT SMBIOSBIOSVersion,Manufacturer,ReleaseDate FROM Win32_BIOS"))
        {
            p.BiosVersion = S(o, "SMBIOSBIOSVersion");
            var date = S(o, "ReleaseDate");
            items.Add(new("BIOS", $"{S(o, "Manufacturer")} {p.BiosVersion}" +
                (date.Length >= 8 ? $" ({date[..4]}-{date[4..6]}-{date[6..8]})" : "")));
        }
        items.Insert(0, new("Type of computer", p.IsLaptop ? "Laptop or tablet" : "Desktop"));
        var fw = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control", "PEFirmwareType", null);
        items.Add(new("Firmware mode", fw switch { 2 => "UEFI", 1 => "Legacy BIOS", _ => "Not reported" }));
        var sb = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\SecureBoot\State", "UEFISecureBootEnabled", null);
        items.Add(new("Secure Boot", sb switch { 1 => "On", 0 => "Off", _ => "Not reported" }));
        return new("Motherboard and firmware", items);
    }

    private static InfoSection Memory(HardwareProfile p)
    {
        var items = new List<InfoItem>();
        foreach (var o in Query("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem"))
            p.RamBytes = Convert.ToUInt64(o["TotalPhysicalMemory"] ?? 0UL);
        foreach (var o in Query("SELECT FreePhysicalMemory FROM Win32_OperatingSystem"))
            items.Add(new("Available", $"{Convert.ToUInt64(o["FreePhysicalMemory"] ?? 0UL) / 1024} MB"));
        items.Insert(0, new("Total usable", $"{p.RamBytes / 1048576} MB"));
        int n = 0;
        uint? rated = null, configured = null;
        foreach (var o in Query("SELECT Capacity,Speed,ConfiguredClockSpeed,DeviceLocator,Manufacturer,PartNumber FROM Win32_PhysicalMemory"))
        {
            n++;
            rated ??= o["Speed"] as uint?;
            configured ??= o["ConfiguredClockSpeed"] as uint?;
            var part = S(o, "PartNumber");
            items.Add(new($"Module {n} ({S(o, "DeviceLocator")})",
                $"{Convert.ToUInt64(o["Capacity"] ?? 0UL) / 1073741824} GB · {S(o, "ConfiguredClockSpeed")} MT/s" +
                (part.Length > 0 ? $" · {part}" : "")));
        }
        p.MemorySticks = n;
        items.Add(new("Modules", n == 0 ? "Not reported" : $"{n} ({(n % 2 == 0 ? "dual-channel likely" : "single-channel likely")}; slot layout decides)"));
        if (rated is not null && configured is not null)
            items.Add(new("Speed", $"{configured} MT/s configured, {rated} MT/s reported by the module"));
        return new("Memory", items);
    }

    private static InfoSection Storage()
    {
        var items = new List<InfoItem>();
        foreach (var o in Query("SELECT FriendlyName,MediaType,BusType,Size FROM MSFT_PhysicalDisk", @"root\Microsoft\Windows\Storage"))
        {
            var media = Convert.ToInt32(o["MediaType"] ?? 0) switch { 3 => "HDD", 4 => "SSD", 5 => "SCM", _ => "Unknown media" };
            var bus = Convert.ToInt32(o["BusType"] ?? 0) switch { 7 => "USB", 11 => "SATA", 17 => "NVMe", 8 => "RAID", 10 => "SAS", _ => "Other bus" };
            items.Add(new(S(o, "FriendlyName"), $"{media} · {bus} · {Convert.ToUInt64(o["Size"] ?? 0UL) / 1000000000} GB"));
        }
        foreach (var d in DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Fixed))
            items.Add(new($"Volume {d.Name}", $"{d.AvailableFreeSpace / 1073741824} GB free of {d.TotalSize / 1073741824} GB ({d.DriveFormat})"));
        return new("Storage", items);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DEVMODE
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

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DISPLAY_DEVICE
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public int StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplaySettings(string name, int mode, ref DEVMODE dm);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplayDevices(string? device, uint index, ref DISPLAY_DEVICE dd, uint flags);

    private static InfoSection Displays()
    {
        var items = new List<InfoItem>();
        var names = new List<string>();
        foreach (var o in TryQuery("SELECT UserFriendlyName,ManufacturerName FROM WmiMonitorID", @"root\wmi"))
        {
            static string Dec(object? v) => v is ushort[] a ? new string(a.TakeWhile(c => c != 0).Select(c => (char)c).ToArray()) : "";
            names.Add($"{Dec(o["ManufacturerName"])} {Dec(o["UserFriendlyName"])}".Trim());
        }
        var conns = TryQuery("SELECT VideoOutputTechnology FROM WmiMonitorConnectionParams", @"root\wmi")
            .Select(o => Convert.ToInt64(o["VideoOutputTechnology"] ?? -1L) switch
            {
                5 => "HDMI", 10 or 11 => "DisplayPort", 4 => "DVI", 0 => "VGA", 0x80000000 => "Internal", _ => "Other"
            }).ToList();
        for (int i = 0; i < names.Count; i++)
            items.Add(new($"Monitor {i + 1}", names[i] + (i < conns.Count ? $" · {conns[i]}" : "")));

        var dd = new DISPLAY_DEVICE { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
        for (uint i = 0; EnumDisplayDevices(null, i, ref dd, 0); i++, dd.cb = Marshal.SizeOf<DISPLAY_DEVICE>())
        {
            if ((dd.StateFlags & 1) == 0) continue; // DISPLAY_DEVICE_ATTACHED_TO_DESKTOP
            var dm = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
            if (!EnumDisplaySettings(dd.DeviceName, -1 /*ENUM_CURRENT_SETTINGS*/, ref dm)) continue;
            var cur = dm;
            var rates = new SortedSet<int>();
            for (int m = 0; EnumDisplaySettings(dd.DeviceName, m, ref dm); m++)
                if (dm.dmPelsWidth == cur.dmPelsWidth && dm.dmPelsHeight == cur.dmPelsHeight) rates.Add(dm.dmDisplayFrequency);
            items.Add(new($"Output {dd.DeviceName.TrimStart('\\', '.')}",
                $"{cur.dmPelsWidth}x{cur.dmPelsHeight} @ {cur.dmDisplayFrequency} Hz · available at this resolution: {string.Join(", ", rates)} Hz"));
            var max = rates.Count > 0 ? rates.Max : 0;
            if (max > cur.dmDisplayFrequency)
                items.Add(new("Refresh rate notice", $"Running at {cur.dmDisplayFrequency} Hz while {max} Hz is available"));
        }
        items.Add(new("VRR / G-SYNC / FreeSync", "Not exposed reliably by Windows; check the GPU control panel and monitor OSD"));
        return new("Displays", items);
    }

    private static InfoSection Input()
    {
        var items = new List<InfoItem>();
        static string Bus(string pnp) =>
            pnp.StartsWith("HID", StringComparison.OrdinalIgnoreCase) && pnp.Contains("VID_") ? "USB HID"
            : pnp.StartsWith("USB", StringComparison.OrdinalIgnoreCase) ? "USB"
            : pnp.StartsWith("BTH", StringComparison.OrdinalIgnoreCase) || pnp.Contains("BTHENUM") ? "Bluetooth"
            : pnp.StartsWith("ACPI", StringComparison.OrdinalIgnoreCase) ? "PS/2 / ACPI" : "Other";
        foreach (var o in Query("SELECT Name,PNPDeviceID FROM Win32_PointingDevice"))
            items.Add(new("Pointing device", $"{S(o, "Name")} · {Bus(S(o, "PNPDeviceID"))}"));
        foreach (var o in Query("SELECT Name,PNPDeviceID FROM Win32_Keyboard"))
            items.Add(new("Keyboard", $"{S(o, "Name")} · {Bus(S(o, "PNPDeviceID"))}"));
        items.Add(new("Polling rate", "Not exposed by Windows. Measure it in Advanced Tools while moving the mouse."));
        return new("Mouse and keyboard", items);
    }

    private static InfoSection Net(HardwareProfile p)
    {
        var items = new List<InfoItem>();
        foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
        {
            var kind = n.NetworkInterfaceType switch
            {
                NetworkInterfaceType.Ethernet or NetworkInterfaceType.GigabitEthernet or NetworkInterfaceType.FastEthernetT => "Ethernet",
                NetworkInterfaceType.Wireless80211 => "Wi-Fi",
                _ => null
            };
            if (kind is null) continue;
            var d = n.Description;
            if (d.Contains("Virtual", StringComparison.OrdinalIgnoreCase) || d.Contains("Hyper-V", StringComparison.OrdinalIgnoreCase)
                || d.Contains("VPN", StringComparison.OrdinalIgnoreCase) || d.Contains("TAP-", StringComparison.OrdinalIgnoreCase)
                || d.Contains("Bluetooth", StringComparison.OrdinalIgnoreCase) || d.Contains("Kernel Debug", StringComparison.OrdinalIgnoreCase)) continue;
            using (var card = Network.ActiveAdapter.ClassKey(n.Id)) if (card is null) continue; // Windows also lists its packet filters ("...-QoS Packet Scheduler-0000")
            var up = n.OperationalStatus == OperationalStatus.Up;
            p.Network.Add(new(n.Name, d, kind, up, up ? n.Speed : 0));
            items.Add(new($"{kind}: {n.Name}", $"{d} · {(up ? $"connected, {n.Speed / 1_000_000} Mbps link" : "disconnected")}"));
        }
        var bt = Query("SELECT Name,Status FROM Win32_PnPEntity WHERE PNPClass='Bluetooth'").Select(o => S(o, "Name")).Where(s => s.Length > 0).ToList();
        items.Add(new("Bluetooth", bt.Count > 0 ? $"{bt.Count} Bluetooth device entries present" : "No Bluetooth adapter detected"));
        items.Add(new("Active connection type", p.WiredActive ? "Ethernet" : p.WirelessActive ? "Wi-Fi" : "None detected"));
        return new("Network", items);
    }
}
