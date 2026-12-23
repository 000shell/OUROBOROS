using System.IO;
using System.Text.Json;
using Ouroboros.Core.Detection;
using Ouroboros.Core.Engine;
using Ouroboros.Core.Hardware;
using Ouroboros.Core.Platform;
using Ouroboros.Core.Services;
using Ouroboros.Core.Startup;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.App.Infrastructure;

public sealed class AppSettings
{
    public bool RestorePointBeforeChanges { get; set; } = true;
    public bool SnapshotBeforeChanges { get; set; } = true;
    /// <summary>"en" or "pt"; null follows the Windows display language.</summary>
    public string? Language { get; set; }

    /// <summary>Reads only the language, before the rest of the app starts (the intro is already localized).</summary>
    public static string? EarlyLanguage()
    {
        try
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OUROBOROS", "settings.json");
            return File.Exists(path) ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path))?.Language : null;
        }
        catch { return null; }
    }
}

/// <summary>Process-wide services, created once at startup after hardware detection.</summary>
public static class AppState
{
    public static StateStore Store { get; private set; } = null!;
    public static TweakEngine Engine { get; private set; } = null!;
    public static SnapshotService Snapshots { get; private set; } = null!;
    public static HardwareProfile Hardware { get; private set; } = null!;
    public static WindowsProfile Windows { get; private set; } = null!;
    public static List<TweakDefinition> Database { get; private set; } = [];
    /// <summary>Device-specific tweaks for this PC (network adapters, radios, displays) plus applied ones whose device is gone.</summary>
    public static List<TweakDefinition> Generated { get; private set; } = [];
    public static IEnumerable<TweakDefinition> AllTweaks => Database.Concat(Generated);

    public static void RefreshGenerated()
    {
        var ids = new List<string>();
        try
        {
            foreach (var nic in GeneratedTweaks.Adapters())
                foreach (var (p, _) in nic.PowerProperties) ids.Add(GeneratedTweaks.NicId(nic, p));
            ids.AddRange(GeneratedTweaks.RepairIds());
            ids.AddRange(GeneratedTweaks.Radios().Select(GeneratedTweaks.RadioId));
            ids.AddRange(GeneratedTweaks.UsbInputDevices().Select(GeneratedTweaks.UsbPowerId));
            ids.AddRange(GeneratedTweaks.Outputs().Where(o => o.MaxHz > o.CurrentHz).Select(GeneratedTweaks.DisplayId));
        }
        catch (Exception e) { Log($"Device scan failed: {e.Message}"); }
        ids.AddRange(Engine.AppliedDefinitions.Select(t => t.Id).Where(id => id.StartsWith("nic:") || id.StartsWith("nicfix:") || id.StartsWith("dns:") || id.StartsWith("tcp:") || id.StartsWith("clock:") || id.StartsWith("radio:") || id.StartsWith("display:") || id.StartsWith("usbpm:")));
        Generated = ids.Distinct(StringComparer.OrdinalIgnoreCase).Select(Engine.TryGet).OfType<TweakDefinition>().ToList();
    }
    public static AppSettings Settings { get; private set; } = new();
    public static ISystemAccess System => LiveSystemAccess.Instance;
    public static string Version => typeof(AppState).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    /// <summary>Set once a restore point and snapshot were taken in this session.</summary>
    public static bool SafetyNetDone { get; set; }

    private static string SettingsPath => Path.Combine(Store.Root, "settings.json");

    public static void Initialize()
    {
        Store = new StateStore();
        try { Settings = File.Exists(SettingsPath) ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath)) ?? new() : new(); }
        catch (Exception e) when (e is JsonException or IOException) { Log("settings unreadable, using defaults: " + e.Message); Settings = new(); }
        Hardware = HardwareDetector.Detect();
        Windows = WindowsDetector.Detect();
        var all = TweakRepository.LoadBuiltIn();
        Database = all.Where(t => !t.Retired).ToList();   // the engine knows the retired ones too, to restore them
        var ctx = new SystemContext(Hardware.CpuVendor, Hardware.GpuVendors.ToList(), Windows.Build, Hardware.WiredActive);
        Engine = new TweakEngine(all, System, Store, ctx)
        {
            Resolver = id => ServiceManager.FromId(id) ?? StartupManager.FromId(id) ?? GeneratedTweaks.FromId(id)
        };
        Snapshots = new SnapshotService(System, Store);
        RefreshGenerated();
    }

    /// <summary>Something changed since the last detection.</summary>
    public static bool DetectionStale { get; set; }

    /// <summary>Reads the hardware, Windows and connected devices again. Slow: call it off the UI thread.</summary>
    public static void Redetect()
    {
        DetectionStale = false;
        var hw = HardwareDetector.Detect();
        var win = WindowsDetector.Detect();
        Hardware = hw;
        Windows = win;
        Engine.Context = new SystemContext(hw.CpuVendor, hw.GpuVendors.ToList(), win.Build, hw.WiredActive);
        RefreshGenerated();
    }

    public static void SaveSettings() => File.WriteAllText(SettingsPath, JsonSerializer.Serialize(Settings));

    public static void Log(string message)
    {
        try { File.AppendAllText(Path.Combine(Store?.LogDir ?? Path.GetTempPath(), $"ouroboros-{DateTime.Now:yyyyMMdd}.log"), $"{DateTime.Now:HH:mm:ss} {message}{Environment.NewLine}"); }
        catch { /* logging must never crash the app */ }
    }
}
