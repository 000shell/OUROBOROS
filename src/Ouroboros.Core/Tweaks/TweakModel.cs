using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ouroboros.Core.Tweaks;

public enum Risk { Low, Medium, High }

/// <summary>Evidence classes from spec section 9.</summary>
public enum Evidence
{
    PerformanceVerified,
    HardwareSpecific,
    Conditional,
    Experimental,
    NoMeasurableBenefit,
    NotRecommended,
    /// <summary>Privacy or quality-of-life change; no performance claim is made.</summary>
    NotPerformance
}

/// <summary>Compatibility states from spec section 26.</summary>
public enum Compatibility
{
    Compatible,
    HardwareSpecific,
    Experimental,
    Unsupported,
    NotDetected,
    BlockedByDependency,
    BlockedByConflict
}

public sealed class TweakRequirements
{
    public int? MinBuild { get; init; }
    public int? MaxBuild { get; init; }
    /// <summary>"Intel" / "AMD". Empty = any.</summary>
    public string[] CpuVendors { get; init; } = [];
    /// <summary>"NVIDIA" / "AMD" / "Intel". Empty = any.</summary>
    public string[] GpuVendors { get; init; } = [];
    /// <summary>Services that must exist on this system (capability detection, spec 4).</summary>
    public string[] Services { get; init; } = [];
    /// <summary>Registry keys that must exist, e.g. a driver key. Existence alone never makes a tweak compatible.</summary>
    public string[] RegistryKeys { get; init; } = [];
    public bool RequiresWiredActive { get; init; }
    /// <summary>A policy that Windows ignores on Home and Pro.</summary>
    public bool EnterpriseOnly { get; init; }
}

/// <summary>
/// Registry and Service have dedicated fields. The other types use Key + Value:
/// Power = "subgroupGuid/settingGuid/ac|dc" on the active power scheme; NvidiaDrs = setting id ("0x1057EB71") in the
/// NVIDIA global driver profile; Device = PnP instance id, Value "Enabled"/"Disabled"; Display = display device
/// name, Value = refresh rate in Hz; Dns = adapter id, Value "ipv4,ipv4|ipv6,ipv6"; Tcp = "autotuning".
/// </summary>
public enum ActionType { Registry, Service, Power, NvidiaDrs, Device, Display, Bcd, Dns, Tcp }

public sealed class TweakAction
{
    public ActionType Type { get; init; }

    // Registry: Path is "HKLM\\SOFTWARE\\..." or "HKCU\\...".
    public string? Path { get; init; }
    public string? Name { get; init; }
    /// <summary>DWord, QWord, String, ExpandString, MultiString. "Delete" removes the value.</summary>
    public string? Kind { get; init; }
    public JsonElement? Value { get; set; }

    /// <summary>What a clean Windows has here, "none" when the value does not exist. Left out when it varies between PCs.</summary>
    public string? WindowsDefault { get; init; }

    /// <summary>The clean Windows value. A policy that nobody configured does not exist, so policies need no entry.</summary>
    [JsonIgnore]
    public string? CleanValue => WindowsDefault ?? (Type == ActionType.Registry && Path!.Contains(@"\Policies\", StringComparison.OrdinalIgnoreCase) ? "none" : null);

    // Service
    public string? Service { get; init; }
    /// <summary>Boot, System, Automatic, AutomaticDelayed, Manual, Disabled.</summary>
    public string? StartType { get; init; }

    // Power, NvidiaDrs, Device, Display
    public string? Key { get; init; }

    [JsonIgnore]
    public string Target => Type switch
    {
        ActionType.Registry => $@"{Path}\{Name}",
        ActionType.Service => $"service:{Service}",
        _ => $"{Type.ToString().ToLowerInvariant()}:{Key}"
    };
}

public sealed class TweakDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Category { get; init; }
    public required string Description { get; init; }
    public required string Technical { get; init; }
    /// <summary>One plain-language sentence for the list. Details stay in Description and Technical (shown in Info).</summary>
    public string Summary { get; init; } = "";
    /// <summary>The Windows/driver name of the setting (for example "Hardware-accelerated GPU scheduling"), shown in Info.</summary>
    public string TechnicalName { get; init; } = "";
    public string Benefits { get; init; } = "";
    public string Drawbacks { get; init; } = "";
    public string SideEffects { get; init; } = "";
    public Risk Risk { get; init; }
    public Evidence Evidence { get; init; }
    public bool RequiresAdmin { get; init; } = true;
    public bool RequiresRestart { get; init; }
    /// <summary>"mouse", "keyboard" or "accessibility": push the new registry values to the running session.</summary>
    public string? Refresh { get; init; }
    /// <summary>Result measured in the OUROBOROS lab, in one or two sentences. Shown as a badge.</summary>
    public string? Lab { get; init; }
    /// <summary>True when the lab measured worse results with the tweak applied; it is kept out of presets.</summary>
    public bool LabWorse { get; init; }
    /// <summary>Measured change with the tweak applied, in percent of average FPS and of the 1% low. Null = not measured.</summary>
    public double? LabFps { get; init; }
    public double? LabLow { get; init; }
    /// <summary>Changes inside this band (percent) are normal variation between identical lab runs.</summary>
    public const double LabNoise = 2.5;
    /// <summary>Spec 0.9: visible badge for tweaks that can interact with anti-cheat.</summary>
    public string? AntiCheatNote { get; init; }
    /// <summary>Spec 10.2: security-related controls get a prominent warning and are never part of presets.</summary>
    public string? SecurityWarning { get; init; }
    public string WindowsVersions { get; init; } = "Windows 10, Windows 11";
    public TweakRequirements Requires { get; init; } = new();
    public string[] DependsOn { get; init; } = [];
    public string[] ConflictsWith { get; init; } = [];
    public string[] References { get; init; } = [];
    public required List<TweakAction> Actions { get; init; }

    /// <summary>No longer offered. Kept so that anyone who applied it with an older version can still restore it.</summary>
    public bool Retired { get; init; }

    /// <summary>Keeps parts of the PC at full power. Never recommended on laptops, where it shortens battery time.</summary>
    public bool UsesMoreBattery { get; init; }

    /// <summary>A matter of taste, fixes a problem most PCs do not have, or turns off something people use: offered, but never recommended or in a preset.</summary>
    public bool Optional { get; init; }

    [JsonIgnore] public bool IsSecurity => SecurityWarning is not null;
}

/// <summary>Original state of one action target, captured before apply.</summary>
public sealed class OriginalValue
{
    public required string Target { get; init; }
    public ActionType Type { get; init; }
    public bool Existed { get; init; }
    public string? Kind { get; init; }
    /// <summary>Serialized value: number as decimal string, strings raw, multi-string joined by \0.</summary>
    public string? Data { get; init; }
}

public sealed class AppliedTweak
{
    public required string Id { get; init; }
    public DateTime AppliedAtUtc { get; init; }
    public required List<OriginalValue> Originals { get; init; }
}

public static class TweakJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };
}
