using System.Management;
using System.Runtime.InteropServices;
using System.Text.Json;
using Ouroboros.Core.Platform;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.Core.Engine;

public sealed class SystemSnapshot
{
    public required string Name { get; init; }
    public DateTime CreatedUtc { get; init; } = DateTime.UtcNow;
    public string AppVersion { get; init; } = "";
    public List<OriginalValue> Values { get; init; } = [];
    public string? FileName { get; set; }
}

public sealed record SnapshotDiff(OriginalValue Saved, string Current);

/// <summary>
/// System snapshots (spec 20): the values of every setting OUROBOROS knows how to change, plus every service
/// start type. A snapshot is not a full system image; restore points cover more and are offered separately.
/// </summary>
public sealed class SnapshotService(ISystemAccess sys, StateStore store)
{
    public SystemSnapshot Capture(string name, IEnumerable<TweakDefinition> tweaks, IEnumerable<string> services)
    {
        var values = new Dictionary<string, OriginalValue>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in tweaks.SelectMany(t => t.Actions).Where(a => a.Type == ActionType.Registry))
        {
            if (values.ContainsKey(a.Target)) continue;
            var v = sys.ReadValue(a.Path!, a.Name!);
            values[a.Target] = new OriginalValue { Target = a.Target, Type = ActionType.Registry, Existed = v is not null, Kind = v?.Kind, Data = v?.Data };
        }
        foreach (var a in tweaks.SelectMany(t => t.Actions).Where(a => a.Type is not (ActionType.Registry or ActionType.Service)))
        {
            if (values.ContainsKey(a.Target)) continue;
            try
            {
                if (!sys.IsAvailable(a.Type, a.Key!)) continue;
                var v = sys.GetSetting(a.Type, a.Key!);
                values[a.Target] = new OriginalValue { Target = a.Target, Type = a.Type, Existed = v is not null, Data = v };
            }
            catch { /* unreadable on this system: not part of the snapshot */ }
        }
        foreach (var s in services)
        {
            var st = sys.GetServiceStartType(s);
            if (st is not null) values[$"service:{s}"] = new OriginalValue { Target = $"service:{s}", Type = ActionType.Service, Existed = true, Data = st };
        }
        var snap = new SystemSnapshot
        {
            Name = name,
            AppVersion = typeof(SnapshotService).Assembly.GetName().Version?.ToString(3) ?? "",
            Values = values.Values.OrderBy(v => v.Target).ToList()
        };
        Save(snap);
        store.AppendHistory("snapshot", name, $"{snap.Values.Count} values");
        return snap;
    }

    public void Save(SystemSnapshot s)
    {
        var slug = new string(s.Name.Where(char.IsLetterOrDigit).Take(40).ToArray());
        s.FileName ??= $"{s.CreatedUtc:yyyyMMdd-HHmmss}-{(slug.Length > 0 ? slug : "snapshot")}.json";
        StateStore.WriteAtomic(Path.Combine(store.SnapshotDir, s.FileName), JsonSerializer.Serialize(s, TweakJson.Options));
    }

    public List<SystemSnapshot> List() =>
        Directory.EnumerateFiles(store.SnapshotDir, "*.json")
            .Select(f => { try { var s = JsonSerializer.Deserialize<SystemSnapshot>(File.ReadAllText(f), TweakJson.Options); if (s is not null) s.FileName = Path.GetFileName(f); return s; } catch { return null; } })
            .OfType<SystemSnapshot>().OrderByDescending(s => s.CreatedUtc).ToList();

    public void Delete(SystemSnapshot s) { if (s.FileName is not null) File.Delete(Path.Combine(store.SnapshotDir, s.FileName)); }

    /// <param name="known">Targets OUROBOROS itself can change. Imported files are untrusted: any other registry or power target is refused.</param>
    public SystemSnapshot Import(string path, IEnumerable<string> known)
    {
        var allowed = known.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var s = JsonSerializer.Deserialize<SystemSnapshot>(File.ReadAllText(path), TweakJson.Options)
                ?? throw new InvalidDataException("The file is not an OUROBOROS snapshot.");
        foreach (var v in s.Values)
        {
            if (v.Type is not (ActionType.Service or ActionType.Device or ActionType.Display) && !allowed.Contains(v.Target))
                throw new InvalidDataException($"Rejected target {v.Target}.");
            if (v.Type == ActionType.Service && (!v.Target.StartsWith("service:") || v.Target.Contains('\\')))
                throw new InvalidDataException($"Rejected target {v.Target}.");
            if (v.Type is ActionType.Device or ActionType.Display)
                throw new InvalidDataException($"Imported snapshots cannot change devices or displays ({v.Target}).");
        }
        s.FileName = null;
        Save(s);
        return s;
    }

    public void Export(SystemSnapshot s, string path) => File.WriteAllText(path, JsonSerializer.Serialize(s, TweakJson.Options));

    private static (string Path, string Name) SplitTarget(string target)
    {
        var i = target.LastIndexOf('\\');
        return (target[..i], target[(i + 1)..]);
    }

    private static string ExtKey(OriginalValue v) => v.Target[(v.Target.IndexOf(':') + 1)..];

    public string CurrentData(OriginalValue v)
    {
        if (v.Type is not (ActionType.Registry or ActionType.Service)) return sys.GetSetting(v.Type, ExtKey(v)) ?? "(not set)";
        if (v.Type == ActionType.Service) return sys.GetServiceStartType(v.Target["service:".Length..]) ?? "(missing)";
        var (p, n) = SplitTarget(v.Target);
        var cur = sys.ReadValue(p, n);
        return cur is null ? "(not set)" : $"{cur.Data} ({cur.Kind})";
    }

    public static string SavedData(OriginalValue v) =>
        v.Type == ActionType.Service ? v.Data ?? "(missing)" : v.Type != ActionType.Registry ? v.Data ?? "(not set)" : v.Existed ? $"{v.Data} ({v.Kind})" : "(not set)";

    public List<SnapshotDiff> Diff(SystemSnapshot s) =>
        s.Values.Select(v => new SnapshotDiff(v, CurrentData(v))).Where(d => d.Current != SavedData(d.Saved)).ToList();

    /// <summary>Writes the saved values back. Returns per-value errors; never stops at the first one.</summary>
    public List<string> RestoreValues(IEnumerable<OriginalValue> values)
    {
        var errors = new List<string>();
        foreach (var v in values)
        {
            try
            {
                if (v.Type == ActionType.Service) sys.SetServiceStartType(v.Target["service:".Length..], v.Data!);
                else if (v.Type != ActionType.Registry)
                {
                    if (v.Existed && v.Data is not null) sys.SetSetting(v.Type, ExtKey(v), v.Data);
                    else sys.ResetSetting(v.Type, ExtKey(v));
                }
                else
                {
                    var (p, n) = SplitTarget(v.Target);
                    if (v.Existed) sys.WriteValue(p, n, v.Kind!, v.Data ?? "");
                    else sys.DeleteValue(p, n);
                }
                store.AppendHistory("snapshot-restore", v.Target, SavedData(v));
            }
            catch (Exception e) { errors.Add($"{v.Target}: {e.Message}"); }
        }
        return errors;
    }
}

public static class RestorePoint
{
    /// <summary>
    /// Creates a System Restore point through WMI and checks that one was really added: Windows silently skips
    /// creation if another point was made in the last 24 hours. Needs administrator rights.
    /// </summary>
    public static (bool Ok, string Message) Create(string description)
    {
        try
        {
            var before = LatestSequence();
            using var cls = new ManagementClass(@"\\.\root\default", "SystemRestore", null);
            using var inParams = cls.GetMethodParameters("CreateRestorePoint");
            inParams["Description"] = description;
            inParams["RestorePointType"] = 12; // MODIFY_SETTINGS
            inParams["EventType"] = 100;       // BEGIN_SYSTEM_CHANGE
            using var result = cls.InvokeMethod("CreateRestorePoint", inParams, null);
            var code = Convert.ToUInt32(result["ReturnValue"]);
            if (code != 0) return (false, $"System Restore returned error {code}. System Protection may be off for drive C:.");
            var after = LatestSequence();
            return after > before
                ? (true, $"Restore point \"{description}\" created.")
                : (false, "Windows skipped the restore point because another one was created in the last 24 hours. That earlier point still covers this change only if nothing else changed since.");
        }
        catch (ManagementException e) { return (false, $"System Restore is not available: {e.Message}"); }
        catch (COMException e) { return (false, $"System Restore is not available: {e.Message}"); }
        catch (UnauthorizedAccessException) { return (false, "Creating a restore point needs administrator rights."); }
    }

    private static uint LatestSequence()
    {
        using var s = new ManagementObjectSearcher(@"root\default", "SELECT SequenceNumber FROM SystemRestore");
        uint max = 0;
        foreach (var o in s.Get()) max = Math.Max(max, Convert.ToUInt32(o["SequenceNumber"]));
        return max;
    }
}
