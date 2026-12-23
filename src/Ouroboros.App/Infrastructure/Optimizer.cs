using System.Management;
using Ouroboros.Core.Cleanup;
using Ouroboros.Core.Engine;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.App.Infrastructure;

/// <summary>
/// The optimization score, the presets and the per-category hints. Every preset is built only from the tweak
/// database (no hidden changes) and goes through Changes.Apply, so it gets the same preview, warnings, restore point
/// and per-change undo as a single tweak.
/// </summary>
public static class Optimizer
{
    public const int Basic = 1, Balanced = 2, Extreme = 3;

    /// <summary>The lowest preset that includes this tweak, or null when no preset may ever apply it.</summary>
    public static int? Level(TweakDefinition t)
    {
        // Never in a preset: security controls (spec 10.2), anti-cheat notices, either-or pairs, turning off radios.
        if (t.IsSecurity || t.Category == "Security & Updates" || t.AntiCheatNote is not null || t.ConflictsWith.Length > 0) return null;
        if (t.Id.StartsWith("radio:", StringComparison.Ordinal) || t.Optional) return null;
        if (t.UsesMoreBattery && AppState.Hardware.IsLaptop) return null;
        if (t.Evidence is Evidence.NotRecommended or Evidence.NoMeasurableBenefit || t.Risk == Risk.High || t.LabWorse) return null;
        // Boot timer settings change results a lot between PCs; only offered by hand until lab tests cover them.
        if (t.Actions.Any(a => a.Type == ActionType.Bcd)) return null;
        if (t.Risk == Risk.Medium || t.Evidence == Evidence.Experimental || t.Refresh == "accessibility") return Extreme;
        if (t.Evidence == Evidence.Conditional) return Balanced;
        return Basic;
    }

    public static bool IsRecommended(TweakDefinition t) => Level(t) <= Balanced && TweakEngine.IsApplicable(AppState.Engine.Evaluate(t.Id).State);

    public sealed record Item(TweakDefinition Tweak, int Level, bool Done);

    /// <summary>Preset candidates that fit this PC, and whether each is already in place.</summary>
    public static List<Item> Items()
    {
        var e = AppState.Engine;
        var list = new List<Item>();
        foreach (var t in AppState.AllTweaks)
        {
            if (Level(t) is not { } level) continue;
            if (!TweakEngine.IsApplicable(e.Evaluate(t.Id).State)) continue;
            list.Add(new Item(t, level, e.IsApplied(t.Id) || e.IsInTargetState(t.Id)));
        }
        return list;
    }

    /// <summary>Percentage of the Balanced preset already in place (Extreme extras are a bonus, not a debt).</summary>
    public static int Score(List<Item> items)
    {
        var target = items.Where(i => i.Level <= Balanced).ToList();
        return target.Count == 0 ? 100 : (int)Math.Round(100.0 * target.Count(i => i.Done) / target.Count);
    }

    public static List<Item> Pending(List<Item> items, int level, IEnumerable<string>? categories = null)
    {
        var cats = categories?.ToHashSet();
        return items.Where(i => !i.Done && i.Level <= level && (cats is null || cats.Contains(i.Tweak.Category))).ToList();
    }
}

/// <summary>Read-only scan of the cleanup categories in the background, shared by the Dashboard and Cleanup pages.</summary>
public static class JunkScanner
{
    private static Task<Dictionary<string, ScanResult>>? _task;
    private static DateTime _started;

    /// <summary>Junk grows while the program is open, so a scan is reused for five minutes at most.</summary>
    public static Task<Dictionary<string, ScanResult>> Results
    {
        get
        {
            if (_task is { IsCompleted: true } && DateTime.UtcNow - _started > TimeSpan.FromMinutes(5)) _task = null;
            if (_task is null) { _started = DateTime.UtcNow; _task = Task.Run(ScanAll); }
            return _task;
        }
    }

    /// <summary>Puts a newer scan of one category in the shared result, so every page shows the same size.</summary>
    public static void Update(ScanResult scan)
    {
        if (_task is not { IsCompletedSuccessfully: true } t || !t.Result.ContainsKey(scan.Category.Id)) return;
        _task = Task.FromResult(new Dictionary<string, ScanResult>(t.Result, StringComparer.OrdinalIgnoreCase) { [scan.Category.Id] = scan });
    }

    public static void Invalidate() => _task = null;

    /// <summary>"Junk": safe to delete with no side effect. Not the Recycle Bin (permanent) nor shader caches (one-time stutter).</summary>
    public static bool IsJunk(CleanupCategory c) => !c.PermanentLoss && !c.IsRecycleBin && !c.MayCauseStutter;

    public static long JunkBytes(Dictionary<string, ScanResult> r) => r.Values.Where(s => IsJunk(s.Category)).Sum(s => s.TotalBytes);

    private static Dictionary<string, ScanResult> ScanAll()
    {
        var d = new Dictionary<string, ScanResult>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in CleanupEngine.Categories.Where(c => c.IsRecycleBin || CleanupEngine.ResolveRoots(c).Any()))
        {
            try { d[c.Id] = CleanupEngine.Scan(c); }
            catch (Exception e) { AppState.Log($"junk scan {c.Id}: {e.Message}"); }
        }
        return d;
    }

    public static string Size(long b) => b >= 1L << 30 ? $"{b / (double)(1L << 30):0.0} GB" : b >= 1 << 20 ? $"{b / (double)(1 << 20):0} MB" : $"{b / 1024.0:0} KB";
}

/// <summary>
/// Installed drivers of the devices that matter for performance, with their age. OUROBOROS does not contact any
/// server, so it cannot know the newest version: the age is an indicator, and the page links to the official source.
/// </summary>
public static class DriverScanner
{
    public sealed record DriverInfo(string Device, string Kind, string Manufacturer, string Version, DateTime? Date)
    {
        public int AgeMonths => Date is { } d ? (int)((DateTime.Now - d).TotalDays / 30.4) : -1;
        /// <summary>0 = recent, 1 = may have an update, 2 = old or generic.</summary>
        public int Status => Manufacturer.Contains("Microsoft", StringComparison.OrdinalIgnoreCase) && Kind == "Graphics" ? 2
            : AgeMonths < 0 ? 1 : AgeMonths < 12 ? 0 : AgeMonths < 24 ? 1 : 2;
    }

    private static Task<List<DriverInfo>>? _task;
    private static DateTime _started;

    /// <summary>Reused for five minutes: a driver can be updated while the program is open.</summary>
    public static Task<List<DriverInfo>> Results
    {
        get
        {
            if (_task is { IsCompleted: true } && DateTime.UtcNow - _started > TimeSpan.FromMinutes(5)) _task = null;
            if (_task is null) { _started = DateTime.UtcNow; _task = Task.Run(Read); }
            return _task;
        }
    }

    public static void Invalidate() => _task = null;

    private static readonly Dictionary<string, string> Classes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["DISPLAY"] = "Graphics", ["NET"] = "Network", ["MEDIA"] = "Audio", ["BLUETOOTH"] = "Bluetooth",
        ["HDC"] = "Storage controller", ["SCSIADAPTER"] = "Storage controller",
    };

    private static List<DriverInfo> Read()
    {
        var list = new List<DriverInfo>();
        try
        {
            using var s = new ManagementObjectSearcher("SELECT DeviceName,DeviceClass,DriverProviderName,DriverVersion,DriverDate,DeviceID FROM Win32_PnPSignedDriver");
            foreach (var o in s.Get())
            {
                var cls = o["DeviceClass"]?.ToString();
                if (cls is null || !Classes.TryGetValue(cls, out var kind)) continue;
                var id = o["DeviceID"]?.ToString() ?? "";
                // Physical devices only: virtual adapters (WAN miniports, VPN, Hyper-V) live under ROOT\ or SWD\.
                if (!(id.StartsWith(@"PCI\", StringComparison.OrdinalIgnoreCase) || id.StartsWith(@"USB\", StringComparison.OrdinalIgnoreCase)
                      || id.StartsWith(@"HDAUDIO\", StringComparison.OrdinalIgnoreCase) || id.StartsWith(@"BTH", StringComparison.OrdinalIgnoreCase))) continue;
                var provider = o["DriverProviderName"]?.ToString() ?? "";
                DateTime? date = null;
                if (o["DriverDate"]?.ToString() is { Length: >= 8 } ds && DateTime.TryParseExact(ds[..8], "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out var dt)) date = dt;
                list.Add(new DriverInfo(o["DeviceName"]?.ToString() ?? "Device", kind, provider, o["DriverVersion"]?.ToString() ?? "", date));
            }
        }
        catch (ManagementException e) { AppState.Log("driver scan: " + e.Message); }
        // One row per device name (multi-function devices report several entries).
        return list.GroupBy(d => d.Device).Select(g => g.First()).OrderBy(d => d.Kind).ThenBy(d => d.Device).ToList();
    }
}
