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
    public bool Animations { get; set; } = true;
    public KeyRepeat KeyRepeat { get; set; } = new();
    /// <summary>Closing the window keeps OUROBOROS next to the clock.</summary>
    public bool TrayIcon { get; set; }
    /// <summary>Pages pinned to the top of the menu, by title.</summary>
    public List<string> Favorites { get; set; } = [];
    public string? LastPage { get; set; }
    /// <summary>Size, position and monitor of the window, as a Win32 WINDOWPLACEMENT.</summary>
    public int[]? Window { get; set; }
    /// <summary>The first-run screens were not finished yet.</summary>
    public bool Welcoming { get; set; }
    /// <summary>Changes that wait for a restart: tweak id and when it was applied or undone. Entries from before the last boot are dropped.</summary>
    public Dictionary<string, DateTime> WaitingForRestart { get; set; } = [];
    /// <summary>One of <see cref="L.Languages"/>; null follows the Windows display language.</summary>
    public string? Language { get; set; }

    /// <summary>Reads the settings before the rest of the app starts: the language of the intro and the place of the window.</summary>
    public static AppSettings? Early()
    {
        try
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OUROBOROS", "settings.json");
            return File.Exists(path) ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path)) : null;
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
    /// <summary>Replaced only by the interface test tool, so that it never changes the PC.</summary>
    public static ISystemAccess System { get; private set; } = LiveSystemAccess.Instance;
    private static string? StoreRoot { get; set; }
    public static string Version => typeof(AppState).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    /// <summary>Set once a restore point and snapshot were taken in this session.</summary>
    public static bool SafetyNetDone { get; set; }

    private static string SettingsPath => Path.Combine(Store.Root, "settings.json");

    public static void Initialize()
    {
        Store = StoreRoot is null ? new StateStore() : new StateStore(StoreRoot);
        try { Settings = File.Exists(SettingsPath) ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath)) ?? new() : new(); }
        catch (Exception e) when (e is JsonException or IOException) { Log("settings unreadable, using defaults: " + e.Message); Settings = new(); }
        if (!File.Exists(SettingsPath)) Settings.Welcoming = true;
        Hardware = HardwareDetector.Detect();
        Windows = WindowsDetector.Detect();
        var all = TweakRepository.LoadBuiltIn();
        Database = all.Where(t => !t.Retired).ToList();   // the engine knows the retired ones too, to restore them
        var ctx = new SystemContext(Hardware.CpuVendor, Hardware.GpuVendors.ToList(), Windows.Build, Hardware.WiredActive, Windows.Edition);
        Engine = new TweakEngine(all, System, Store, ctx)
        {
            Resolver = id => ServiceManager.FromId(id) ?? StartupManager.FromId(id) ?? GeneratedTweaks.FromId(id)
        };
        Settings.KeyRepeat.SetTargets(Engine);
        Snapshots = new SnapshotService(System, Store);
        RefreshGenerated();
        Restarts.Start();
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
        Engine.Context = new SystemContext(hw.CpuVendor, hw.GpuVendors.ToList(), win.Build, hw.WiredActive, win.Edition);
        RefreshGenerated();
    }

    public static void SaveSettings() => File.WriteAllText(SettingsPath, JsonSerializer.Serialize(Settings));

    public static void Log(string message)
    {
        try { File.AppendAllText(Path.Combine(Store?.LogDir ?? Path.GetTempPath(), $"ouroboros-{DateTime.Now:yyyyMMdd}.log"), $"{DateTime.Now:HH:mm:ss} {message}{Environment.NewLine}"); }
        catch { /* logging must never crash the app */ }
    }
}
