using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;
using Ouroboros.Core.Platform;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.Core.Hardware;

/// <summary>
/// Tweaks that only exist for specific devices on this PC: network adapter power-saving properties, Wi-Fi and
/// Bluetooth radios, and display refresh rate. IDs encode the device so the engine can rebuild them after restart.
/// </summary>
public static class GeneratedTweaks
{
    private const string NetClass = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e972-e325-11ce-bfc1-08002be10318}";

    private static string Enc(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    private static string? Dec(string s)
    {
        try
        {
            var b = s.Replace('-', '+').Replace('_', '/');
            return Encoding.UTF8.GetString(Convert.FromBase64String(b.PadRight(b.Length + (4 - b.Length % 4) % 4, '=')));
        }
        catch (FormatException) { return null; }
    }

    public static TweakDefinition? FromId(string id)
    {
        var colon = id.IndexOf(':');
        if (colon < 0) return null;
        var parts = Dec(id[(colon + 1)..])?.Split('|');
        if (parts is null) return null;
        return id[..colon] switch
        {
            "nic" when parts.Length == 3 => NicTweak(id, parts[0], parts[1], parts[2]),
            "radio" when parts.Length == 3 => RadioTweak(id, parts[0], parts[1], parts[2]),
            "display" when parts.Length == 2 && int.TryParse(parts[1], out var hz) => DisplayTweak(id, parts[0], hz),
            "nicfix" when parts.Length == 2 => NicDefaultTweak(id, parts[0], parts[1]),
            "dns" when parts.Length == 3 => DnsTweak(id, parts[0], parts[1], parts[2] == "6"),
            "tcp" when parts.Length == 1 && parts[0] == "autotuning" => AutoTuningTweak(id),
            "clock" when parts.Length == 1 && parts[0] == "useplatformclock" => PlatformClockTweak(id),
            "usbpm" when parts.Length >= 2 => UsbPowerTweak(id, parts[0], parts[1..]),
            _ => null
        };
    }

    // ---------- network adapter power saving ----------

    /// <summary>Friendly and Summary are what the list shows; Label and Explanation are the technical side (Info).</summary>
    public sealed record NicProperty(string Keyword, string Label, string Explanation, string Friendly, string Summary);

    /// <summary>Power-saving keywords. "*" keywords are NDIS standardized; the others are common Realtek/Intel names.</summary>
    public static readonly NicProperty[] NicProperties =
    [
        new("*EEE", "Energy Efficient Ethernet", "IEEE 802.3az: the link sleeps between packets. Waking adds microseconds and some adapter/switch combinations drop the link or add jitter.",
            "Turn off cable energy saving", "The cable connection no longer naps between data packets."),
        new("EEE", "Energy Efficient Ethernet (vendor)", "Vendor version of 802.3az link sleep.",
            "Turn off cable energy saving", "The cable connection no longer naps between data packets."),
        new("AdvancedEEE", "Advanced EEE", "Realtek extension of Energy Efficient Ethernet.",
            "Turn off extra cable energy saving", "Turns off the network card's extra energy-saving mode."),
        new("EnableGreenEthernet", "Green Ethernet", "Lowers transmit power on short cables and when idle.",
            "Turn off Green Ethernet", "The network card keeps full signal strength."),
        new("GigaLite", "Gigabit Lite", "Realtek: links at 500 Mbps to save power.",
            "Allow full gigabit speed", "The connection is no longer limited to 500 Mbps to save power."),
        new("PowerSavingMode", "Power Saving Mode", "Realtek: lowers power when the link is idle.",
            "Turn off network card power saving", "The network card stays fully awake when idle."),
        new("*SelectiveSuspend", "Selective Suspend", "NDIS selective suspend: the adapter (mostly USB adapters) sleeps when idle.",
            "Keep the network adapter awake", "The adapter no longer sleeps when idle."),
        new("*InterruptModeration", "Interrupt Moderation", "The adapter groups several packets into one interrupt to save CPU. Off delivers each packet sooner (tens of microseconds) at the cost of more CPU interrupts under heavy traffic; the gain is rarely measurable in games.",
            "Deliver network data immediately", "The network card passes on each packet right away instead of in batches."),
    ];

    public sealed record NicInfo(string ClassSub, string Description, string InterfaceType, string? InstanceId, List<(NicProperty Prop, string Current)> PowerProperties);

    /// <summary>Physical network adapters from the network class key, including disabled ones.</summary>
    public static List<NicInfo> Adapters()
    {
        var list = new List<NicInfo>();
        using var cls = Registry.LocalMachine.OpenSubKey(NetClass);
        if (cls is null) return list;
        foreach (var sub in cls.GetSubKeyNames().Where(n => n.Length == 4 && n.All(char.IsDigit)))
        {
            using var k = cls.OpenSubKey(sub);
            if (k is null) continue;
            var chars = k.GetValue("Characteristics") is int c ? c : 0;
            if ((chars & 0x4) == 0) continue; // NCF_PHYSICAL
            var ifType = k.GetValue("*IfType")?.ToString();
            var kind = ifType == "71" ? "Wi-Fi" : ifType == "6" ? "Ethernet" : "Other";
            var props = new List<(NicProperty, string)>();
            foreach (var p in NicProperties)
            {
                var cur = k.GetValue(p.Keyword)?.ToString();
                if (cur is null) continue;
                using var en = k.OpenSubKey($@"Ndi\params\{p.Keyword}\enum");
                if (en is null || en.GetValue("0") is null) continue; // the driver must offer "0" (off)
                props.Add((p, cur));
            }
            list.Add(new(sub, k.GetValue("DriverDesc")?.ToString() ?? "Network adapter", kind, k.GetValue("DeviceInstanceID")?.ToString(), props));
        }
        return list;
    }

    public static string NicId(NicInfo nic, NicProperty p) => "nic:" + Enc($"{nic.ClassSub}|{p.Keyword}|0");

    private static TweakDefinition? NicTweak(string id, string sub, string keyword, string value)
    {
        var p = NicProperties.FirstOrDefault(x => x.Keyword == keyword);
        if (p is null || !sub.All(char.IsDigit)) return null;
        var desc = Registry.GetValue($@"HKEY_LOCAL_MACHINE\{NetClass}\{sub}", "DriverDesc", null)?.ToString() ?? $"adapter {sub}";
        var ifType = Registry.GetValue($@"HKEY_LOCAL_MACHINE\{NetClass}\{sub}", "*IfType", null)?.ToString();
        var kind = ifType == "71" ? "Wi-Fi" : ifType == "6" ? "Ethernet" : "network";
        return new TweakDefinition
        {
            Id = id, Category = "Network",
            Name = $"{p.Friendly} ({kind})",
            Summary = p.Summary,
            TechnicalName = $"{desc}: {p.Label} ({keyword}) = {value}",
            Description = $"Turns off {p.Label} on {desc}. {p.Explanation}",
            Technical = $@"Sets the adapter property {keyword} = ""{value}"" in HKLM\{NetClass}\{sub} (the Advanced tab in Device Manager). Takes effect when the adapter restarts: after a reboot, or disable/enable the adapter (a brief disconnect).",
            Benefits = keyword == "*InterruptModeration"
                ? "Each received packet is handed to Windows without waiting for others."
                : "Removes power-saving behavior that can cause link drops or small latency spikes.",
            Drawbacks = keyword == "*InterruptModeration"
                ? "More CPU interrupts during downloads and streaming. It does not lower your ping to game servers."
                : "Slightly higher power use. It does not lower your ping to game servers.",
            // Sleep modes only matter on cards that drop the link; Gigabit Lite limits the speed of every PC that has it.
            Optional = keyword is not ("GigaLite" or "*InterruptModeration"),
            UsesMoreBattery = keyword != "*InterruptModeration", Risk = Risk.Low, Evidence = keyword == "*InterruptModeration" ? Evidence.Experimental : Evidence.Conditional, RequiresRestart = true,
            Actions = [new TweakAction { Type = ActionType.Registry, Path = $@"HKLM\{NetClass}\{sub}", Name = keyword, Kind = "String", Value = JsonSerializer.SerializeToElement(value) }]
        };
    }

    // ---------- back to the driver's defaults ----------

    /// <summary>Options that "ping boost" guides turn off although Microsoft recommends keeping them on.</summary>
    private static readonly Dictionary<string, string> Repairs = new()
    {
        ["*TCPChecksumOffloadIPv4"] = "TCP Checksum Offload (IPv4)", ["*TCPChecksumOffloadIPv6"] = "TCP Checksum Offload (IPv6)",
        ["*UDPChecksumOffloadIPv4"] = "UDP Checksum Offload (IPv4)", ["*UDPChecksumOffloadIPv6"] = "UDP Checksum Offload (IPv6)",
        ["*IPChecksumOffloadIPv4"] = "IPv4 Checksum Offload", ["*LsoV2IPv4"] = "Large Send Offload v2 (IPv4)", ["*LsoV2IPv6"] = "Large Send Offload v2 (IPv6)",
        ["*RSS"] = "Receive Side Scaling", ["*SpeedDuplex"] = "Speed & Duplex",
    };

    /// <summary>Repairs this PC needs: options whose value is not the one the installed driver ships with.</summary>
    public static List<string> RepairIds()
    {
        var ids = new List<string>();
        using var cls = Registry.LocalMachine.OpenSubKey(NetClass);
        foreach (var nic in Adapters())
            foreach (var keyword in Repairs.Keys)
            {
                using var k = cls?.OpenSubKey(nic.ClassSub);
                if (k?.GetValue(keyword) is string cur && DriverDefault(nic.ClassSub, keyword) is { } def && cur != def) ids.Add("nicfix:" + Enc($"{nic.ClassSub}|{keyword}"));
            }
        if (LiveSystemAccess.Instance.GetSetting(ActionType.Tcp, "autotuning") is { } level && level != "Normal") ids.Add(AutoTuningId);
        try { if (BootConfig.Read("useplatformclock") == "Yes") ids.Add(PlatformClockId); }
        catch (InvalidOperationException) { } // bcdedit refuses without administrator rights
        return ids;
    }

    private static string? DriverDefault(string sub, string keyword) =>
        Registry.GetValue($@"HKEY_LOCAL_MACHINE\{NetClass}\{sub}\Ndi\params\{keyword}", "default", null)?.ToString() is { Length: > 0 } d ? d : null;

    private static TweakDefinition? NicDefaultTweak(string id, string sub, string keyword)
    {
        if (!Repairs.TryGetValue(keyword, out var label) || sub.Length != 4 || !sub.All(char.IsDigit) || DriverDefault(sub, keyword) is not { } value) return null;
        var desc = Registry.GetValue($@"HKEY_LOCAL_MACHINE\{NetClass}\{sub}", "DriverDesc", null)?.ToString() ?? $"adapter {sub}";
        var speed = keyword == "*SpeedDuplex";
        return new TweakDefinition
        {
            Id = id, Category = "Network",
            Name = speed ? "Let the network card choose the best speed" : $"Repair a network card option ({label})",
            Summary = speed ? "A fixed speed was set by hand. Automatic is right for almost every router." : "This option was changed from the manufacturer's default, usually by another optimizer.",
            TechnicalName = $"{desc}: {label} ({keyword}) = {value}",
            Description = "Returns this network card option to the default that its own driver ships with.",
            Technical = $@"Sets the adapter property {keyword} = ""{value}"" in HKLM\{NetClass}\{sub} (the Advanced tab in Device Manager). The value is read from the installed driver, not from a fixed list. Takes effect when the adapter restarts: after a reboot, or disable/enable the adapter (a brief disconnect).",
            Benefits = speed ? "A fixed speed can cause a slow link or lost packets when the router uses automatic." : "The network card does this work instead of the processor. Microsoft recommends keeping it on, even for low latency.",
            Drawbacks = "If you changed this on purpose to work around a faulty driver, keep your value. It does not lower your ping to game servers.",
            Risk = Risk.Low, Evidence = Evidence.Conditional, RequiresRestart = true,
            References = ["https://learn.microsoft.com/windows-server/networking/technologies/network-subsystem/net-sub-performance-tuning-nics"],
            Actions = [new TweakAction { Type = ActionType.Registry, Path = $@"HKLM\{NetClass}\{sub}", Name = keyword, Kind = "String", Value = JsonSerializer.SerializeToElement(value) }]
        };
    }

    public static readonly string AutoTuningId = "tcp:" + Enc("autotuning");

    private static TweakDefinition AutoTuningTweak(string id) => new()
    {
        Id = id, Category = "Network",
        Name = "Repair the Windows download window",
        Summary = "TCP auto-tuning was limited, which can make downloads slow.",
        TechnicalName = "TCP Receive Window Auto-Tuning Level = normal",
        Description = "Returns TCP auto-tuning to the Windows default. Some guides turn it off to \"lower ping\", which limits download speed.",
        Technical = "Runs netsh int tcp set global autotuninglevel=normal. Takes effect for new connections, without a restart.",
        Benefits = "Downloads can use the full speed of the connection again.",
        Drawbacks = "A very old router with a faulty firewall may work better with it limited. It does not lower your ping to game servers.",
        Risk = Risk.Low, Evidence = Evidence.Conditional,
        References = ["https://learn.microsoft.com/troubleshoot/windows-server/networking/tcpip-performance-known-issues"],
        Actions = [new TweakAction { Type = ActionType.Tcp, Key = "autotuning", Value = JsonSerializer.SerializeToElement("Normal") }]
    };

    public static readonly string PlatformClockId = "clock:" + Enc("useplatformclock");

    private static TweakDefinition PlatformClockTweak(string id) => new()
    {
        Id = id, Category = "CPU & Power",
        Name = "Repair the Windows clock source",
        Summary = "A slow debugging clock was forced, usually by another optimizer.",
        TechnicalName = "bcdedit: useplatformclock no",
        Description = "Lets Windows use the fast clock inside the processor again. Some guides force the motherboard clock (HPET), which games read far more slowly.",
        Technical = "Runs bcdedit /set {current} useplatformclock no, which is the same as the Windows default. Microsoft documents the forced clock for debugging only. Takes effect after a restart.",
        Benefits = "Games and drivers read the time thousands of times per second; the processor clock answers much faster.",
        Drawbacks = "None of note.",
        Risk = Risk.Low, Evidence = Evidence.Conditional, RequiresRestart = true,
        AntiCheatNote = "It changes how Windows starts and keeps time. We know of no ban for it, but anti-cheats such as FACEIT and Vanguard do not publish what they check. Restore it if a game refuses to start.",
        References = ["https://learn.microsoft.com/windows-hardware/drivers/devtest/bcdedit--set"],
        Actions = [new TweakAction { Type = ActionType.Bcd, Key = "useplatformclock", Value = JsonSerializer.SerializeToElement("No") }]
    };

    // ---------- DNS servers ----------

    public sealed record DnsProvider(string Name, string Ipv4, string Ipv6)
    {
        public string First => Ipv4.Split(',')[0];
    }

    public static readonly DnsProvider[] DnsProviders =
    [
        new("Cloudflare", "1.1.1.1,1.0.0.1", "2606:4700:4700::1111,2606:4700:4700::1001"),
        new("Google", "8.8.8.8,8.8.4.4", "2001:4860:4860::8888,2001:4860:4860::8844"),
        new("Quad9", "9.9.9.9,149.112.112.112", "2620:fe::fe,2620:fe::9"),
    ];

    /// <param name="ipv6">True when the adapter has an IPv6 route: otherwise Windows would keep asking the router over IPv6.</param>
    public static string DnsId(string adapterId, string provider, bool ipv6) => "dns:" + Enc($"{adapterId}|{provider}|{(ipv6 ? "6" : "4")}");

    private static TweakDefinition? DnsTweak(string id, string adapter, string provider, bool ipv6)
    {
        if (!Guid.TryParse(adapter, out var guid) || DnsProviders.FirstOrDefault(p => p.Name == provider) is not { } p) return null;
        return new()
        {
            Id = id, Category = "Network",
            Name = $"Use {p.Name} DNS",
            Summary = "Site names are looked up by another service. It does not change your ping in a match.",
            TechnicalName = $"DNS servers = {p.Ipv4}{(ipv6 ? "," + p.Ipv6 : "")}",
            Description = $"Sets {p.Name} as the DNS service of this network adapter. DNS turns a site name into an address before the connection starts.",
            Technical = "Sets the fixed DNS servers of the adapter with the Windows function SetInterfaceDnsSettings, the same setting as in Windows Settings. Takes effect at once.",
            Benefits = "Sites and stores can start opening sooner when your current DNS is slow or unstable.",
            Drawbacks = $"{p.Name} sees the names of the sites you open, instead of your provider. Ad blocking, parental controls or company names that depend on your current DNS stop working.",
            Optional = true, Risk = Risk.Low, Evidence = Evidence.Conditional,
            Requires = new TweakRequirements { MinBuild = 19041 },
            References = ["https://learn.microsoft.com/windows/win32/api/netioapi/nf-netioapi-setinterfacednssettings"],
            Actions = [new TweakAction { Type = ActionType.Dns, Key = guid.ToString("B").ToUpperInvariant(), Value = JsonSerializer.SerializeToElement($"{p.Ipv4}|{(ipv6 ? p.Ipv6 : "")}") }]
        };
    }

    // ---------- Wi-Fi and Bluetooth radios ----------

    public sealed record Radio(string Kind, string Name, string InstanceId, string State);

    public static List<Radio> Radios()
    {
        var list = new List<Radio>();
        foreach (var nic in Adapters().Where(n => n.InterfaceType == "Wi-Fi" && n.InstanceId is not null))
            list.Add(new("Wi-Fi", nic.Description, nic.InstanceId!, LiveSystemAccess.Instance.GetSetting(ActionType.Device, nic.InstanceId!) ?? "Not present"));
        try
        {
            using var s = new ManagementObjectSearcher("SELECT Name,PNPDeviceID FROM Win32_PnPEntity WHERE PNPClass='Bluetooth'");
            foreach (var o in s.Get())
            {
                var pnp = o["PNPDeviceID"]?.ToString() ?? "";
                if (!(pnp.StartsWith(@"USB\", StringComparison.OrdinalIgnoreCase) || pnp.StartsWith(@"PCI\", StringComparison.OrdinalIgnoreCase))) continue; // the radio, not paired devices
                list.Add(new("Bluetooth", o["Name"]?.ToString() ?? "Bluetooth adapter", pnp, LiveSystemAccess.Instance.GetSetting(ActionType.Device, pnp) ?? "Not present"));
            }
        }
        catch (ManagementException) { /* WMI unavailable: no Bluetooth list */ }
        return list;
    }

    public static string RadioId(Radio r) => "radio:" + Enc($"{r.Kind}|{r.InstanceId}|Disabled");

    private static TweakDefinition? RadioTweak(string id, string kind, string instanceId, string state) =>
        // The id comes from disk and ends up on a command line: accept only plain USB and PCI instance ids.
        kind is not ("Wi-Fi" or "Bluetooth") || state != "Disabled" || !System.Text.RegularExpressions.Regex.IsMatch(instanceId, @"^(USB|PCI)\\[\w&.\-\\{}#]+$") ? null : new()
    {
        Id = id, Category = "Network",
        Name = $"Turn off {kind}",
        Summary = "Only offered while a network cable is connected.",
        TechnicalName = $"Disable the {kind} adapter in Device Manager ({instanceId})",
        Description = $"Disables the {kind} adapter in Device Manager. Use this only when you are connected by Ethernet.",
        Technical = $"Runs pnputil /disable-device for {instanceId}. The device stays installed; Restore enables it again. OUROBOROS only offers this while an Ethernet connection is active, so your only connection is never turned off.",
        Benefits = kind == "Wi-Fi"
            ? "No background Wi-Fi scans (which can cause periodic latency spikes on some adapters) and no accidental switch to Wi-Fi."
            : "No Bluetooth radio activity or driver interrupts. Bluetooth headsets, controllers and mice stop working.",
        Drawbacks = $"{kind} is unavailable until restored.",
        Risk = Risk.Low, Evidence = Evidence.Conditional,
        Requires = new TweakRequirements { MinBuild = 19041, RequiresWiredActive = true },
        Actions = [new TweakAction { Type = ActionType.Device, Key = instanceId, Value = JsonSerializer.SerializeToElement(state) }]
    };

    // ---------- per-device USB power management ----------

    private const string UsbEnum = @"SYSTEM\CurrentControlSet\Enum\USB";

    public sealed record UsbInputDevice(string VidPid, List<string> InstanceKeys);

    /// <summary>
    /// Present USB input devices (HidUsb) whose "Allow the computer to turn off this device to save power" box is
    /// checked, grouped by VID/PID so one mouse or keyboard is one tweak even when it has several interfaces.
    /// </summary>
    public static List<UsbInputDevice> UsbInputDevices()
    {
        var groups = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        using var usb = Registry.LocalMachine.OpenSubKey(UsbEnum);
        if (usb is null) return [];
        foreach (var hw in usb.GetSubKeyNames().Where(n => n.StartsWith("VID_", StringComparison.OrdinalIgnoreCase)))
        {
            using var hwKey = usb.OpenSubKey(hw);
            if (hwKey is null) continue;
            foreach (var inst in hwKey.GetSubKeyNames())
            {
                using var k = hwKey.OpenSubKey(inst);
                if (k?.GetValue("Service")?.ToString() is not { } svc || !svc.Equals("HidUsb", StringComparison.OrdinalIgnoreCase)) continue;
                if (k.OpenSubKey("Device Parameters")?.GetValue("EnhancedPowerManagementEnabled") is not int) continue;
                if (Devices.State($@"USB\{hw}\{inst}") is null) continue; // not connected now
                var vidPid = string.Join('&', hw.Split('&').Take(2));
                (groups.TryGetValue(vidPid, out var l) ? l : groups[vidPid] = []).Add($@"{hw}\{inst}");
            }
        }
        return groups.Select(g => new UsbInputDevice(g.Key, g.Value)).ToList();
    }

    public static string UsbPowerId(UsbInputDevice d) => "usbpm:" + Enc(string.Join('|', [d.VidPid, .. d.InstanceKeys]));

    private static TweakDefinition? UsbPowerTweak(string id, string vidPid, string[] instanceKeys)
    {
        // The id comes from disk (applied.json) or the UI: accept only plain Enum\USB instance paths.
        if (instanceKeys.Any(k => k.Contains("..") || k.Count(c => c == '\\') != 1 || !k.StartsWith("VID_", StringComparison.OrdinalIgnoreCase))) return null;
        var (kind, product) = UsbIdentity(vidPid, instanceKeys);
        return new TweakDefinition
        {
            Id = id, Category = "USB & HID",
            Name = $"Keep USB power on for your {kind}" + (product is null ? "" : $" ({product})"),
            Summary = "Only helps if it takes time to respond after being idle.",
            TechnicalName = $"USB input device {vidPid}{(product is null ? "" : $" \"{product}\"")}: EnhancedPowerManagementEnabled = 0",
            Description = $"Clears \"Allow the computer to turn off this device to save power\" in Device Manager for this USB {kind}{(product is null ? "" : $" ({product})")}.",
            Technical = $@"Sets Device Parameters\EnhancedPowerManagementEnabled = 0 under HKLM\{UsbEnum}\ for {string.Join(", ", instanceKeys)}. " +
                        "Takes effect when the device is reconnected or after a restart. Devices in active use are rarely suspended, so the effect is usually only after idle periods.",
            Benefits = "The device cannot be suspended by Windows, so there is no wake-up delay on the first input after idle.",
            Drawbacks = "Slightly higher power use. It only affects what is plugged into the USB port: a wireless mouse or keyboard still sleeps by its own timer.",
            Optional = true, UsesMoreBattery = true, Risk = Risk.Low, Evidence = Evidence.Conditional, RequiresRestart = true,
            Actions = instanceKeys.Select(k => new TweakAction
            {
                Type = ActionType.Registry, Path = $@"HKLM\{UsbEnum}\{k}\Device Parameters", Name = "EnhancedPowerManagementEnabled",
                Kind = "DWord", Value = JsonSerializer.SerializeToElement(0)
            }).ToList()
        };
    }

    private static readonly Dictionary<string, (string, string?)> IdentityCache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// What the device is, in plain words: "mouse", "keyboard", "mouse and keyboard" or "USB device" (from the HID
    /// classes Windows assigned to its interfaces), and the product name the device reports, when it reports one.
    /// </summary>
    private static (string Kind, string? Product) UsbIdentity(string vidPid, string[] instanceKeys)
    {
        lock (IdentityCache)
            if (IdentityCache.TryGetValue(vidPid, out var cached)) return cached;
        var classes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var hid = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\HID");
            foreach (var name in hid?.GetSubKeyNames().Where(n => n.StartsWith(vidPid, StringComparison.OrdinalIgnoreCase)) ?? [])
            {
                using var dev = hid!.OpenSubKey(name);
                foreach (var inst in dev?.GetSubKeyNames() ?? [])
                    // Class is often empty; the function driver tells it apart: mouhid = mouse, kbdhid = keyboard.
                    switch (dev!.OpenSubKey(inst)?.GetValue("Service")?.ToString()?.ToLowerInvariant()) { case "mouhid": classes.Add("Mouse"); break; case "kbdhid": classes.Add("Keyboard"); break; }
            }
        }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException) { }
        string? product = instanceKeys.Select(k => Devices.BusReportedName($@"USB\{k}")).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n))?.Trim();
        bool mouse = classes.Contains("Mouse"), keyboard = classes.Contains("Keyboard");
        if (mouse && keyboard && product is not null)
        {
            // Gaming mice often expose a keyboard interface for macros (and keyboards a mouse one): trust the product name.
            if (product.Contains("mouse", StringComparison.OrdinalIgnoreCase)) keyboard = false;
            else if (product.Contains("keyboard", StringComparison.OrdinalIgnoreCase) || product.Contains("kb", StringComparison.OrdinalIgnoreCase)) mouse = false;
        }
        var kind = mouse && keyboard ? "mouse and keyboard" : mouse ? "mouse" : keyboard ? "keyboard" : "USB device";
        var result = (kind, product);
        lock (IdentityCache) IdentityCache[vidPid] = result;
        return result;
    }

    // ---------- display refresh rate ----------

    public sealed record OutputInfo(string Device, int Width, int Height, int CurrentHz, int MaxHz);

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
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool EnumDisplayDevices(string? device, uint index, ref DISPLAY_DEVICE dd, uint flags);

    public static List<OutputInfo> Outputs()
    {
        var list = new List<OutputInfo>();
        var dd = new DISPLAY_DEVICE { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
        for (uint i = 0; EnumDisplayDevices(null, i, ref dd, 0); i++, dd.cb = Marshal.SizeOf<DISPLAY_DEVICE>())
        {
            if ((dd.StateFlags & 1) == 0) continue;
            var dm = new DisplayModes.DEVMODE { dmSize = (short)Marshal.SizeOf<DisplayModes.DEVMODE>() };
            if (!DisplayModes.EnumDisplaySettings(dd.DeviceName, -1, ref dm)) continue;
            var cur = dm;
            int max = cur.dmDisplayFrequency;
            for (int m = 0; DisplayModes.EnumDisplaySettings(dd.DeviceName, m, ref dm); m++)
                if (dm.dmPelsWidth == cur.dmPelsWidth && dm.dmPelsHeight == cur.dmPelsHeight && dm.dmBitsPerPel == cur.dmBitsPerPel)
                    max = Math.Max(max, dm.dmDisplayFrequency);
            list.Add(new(dd.DeviceName, cur.dmPelsWidth, cur.dmPelsHeight, cur.dmDisplayFrequency, max));
        }
        return list;
    }

    public static string DisplayId(OutputInfo o) => "display:" + Enc($"{o.Device}|{o.MaxHz}");

    private static string MonitorNumber(string device)
    {
        var digits = new string(device.Where(char.IsDigit).ToArray());
        return digits.Length > 0 ? digits : "1";
    }

    private static TweakDefinition DisplayTweak(string id, string device, int hz) => new()
    {
        Id = id, Category = "Display",
        Name = $"Run monitor {MonitorNumber(device)} at its full {hz} Hz",
        Summary = $"This monitor supports {hz} Hz, but Windows is using a lower rate.",
        TechnicalName = $"{device}: ChangeDisplaySettingsEx, {hz} Hz",
        Description = $"Switches {device.TrimStart('\\', '.')} to {hz} Hz at its current resolution. Windows often leaves new monitors at 60 Hz.",
        Technical = $"Calls ChangeDisplaySettingsEx with dmDisplayFrequency = {hz} and saves it to the display configuration. Restore switches back to the previous rate.",
        Benefits = "Each frame is shown sooner and motion is smoother; the display refresh interval drops (for example 16.7 ms at 60 Hz, 5.6 ms at 180 Hz).",
        Drawbacks = "If the cable or port cannot carry the rate, the screen may go black: it returns after a restart, or Restore it from another display.",
        Risk = Risk.Low, Evidence = Evidence.HardwareSpecific, RequiresAdmin = false,
        Actions = [new TweakAction { Type = ActionType.Display, Key = device, Value = JsonSerializer.SerializeToElement(hz.ToString()) }]
    };
}
