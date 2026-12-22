using System.Text.Json;
using Ouroboros.Core.Platform;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.Core.Engine;

/// <summary>Facts about this PC that compatibility rules need.</summary>
public sealed record SystemContext(string CpuVendor, IReadOnlyCollection<string> GpuVendors, int Build, bool WiredActive);

public sealed record Evaluation(Compatibility State, string Reason);

public sealed class TweakException(string message, Exception? inner = null) : Exception(message, inner);

public sealed record ApplyPlan(List<TweakDefinition> Ordered, List<(TweakDefinition Tweak, string Reason)> Blocked);

/// <summary>
/// Applies, verifies and restores declarative tweaks. Owns the dependency graph (spec 19), conflict
/// detection (spec 21), snapshots of original values (spec 20) and the pending-changes journal (spec 0.11).
/// </summary>
public sealed class TweakEngine
{
    private readonly Dictionary<string, TweakDefinition> _tweaks;
    private readonly ISystemAccess _sys;
    private readonly StateStore _store;
    private readonly SystemContext _ctx;
    private Dictionary<string, AppliedTweak> _applied;

    public TweakEngine(IEnumerable<TweakDefinition> tweaks, ISystemAccess sys, StateStore store, SystemContext ctx)
    {
        _tweaks = tweaks.ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);
        _sys = sys;
        _store = store;
        _ctx = ctx;
        _applied = store.LoadApplied();
    }

    public IReadOnlyCollection<TweakDefinition> All => _tweaks.Values;
    public IReadOnlyDictionary<string, AppliedTweak> Applied => _applied;
    /// <summary>Builds definitions for generated tweaks (services, startup entries) on demand.</summary>
    public Func<string, TweakDefinition?>? Resolver { get; set; }

    public TweakDefinition Get(string id) => TryGet(id) ?? throw new TweakException($"Unknown tweak '{id}'.");

    public TweakDefinition? TryGet(string id)
    {
        if (_tweaks.TryGetValue(id, out var t)) return t;
        if (Resolver?.Invoke(id) is { } made) return _tweaks[id] = made;
        return null;
    }

    /// <summary>Applied tweaks whose definition is known (database or generated).</summary>
    public IEnumerable<TweakDefinition> AppliedDefinitions => _applied.Keys.Select(TryGet).OfType<TweakDefinition>();
    public bool IsApplied(string id) => _applied.ContainsKey(id);

    // ---------- values ----------

    internal static string TargetData(TweakAction a)
    {
        if (a.Value is not JsonElement v) return "";
        return v.ValueKind switch
        {
            JsonValueKind.Number => a.Kind is "QWord" ? v.GetUInt64().ToString() : unchecked((uint)v.GetInt64()).ToString(),
            JsonValueKind.Array => string.Join('\0', v.EnumerateArray().Select(e => e.GetString())),
            _ => v.GetString() ?? ""
        };
    }

    private OriginalValue Capture(TweakAction a)
    {
        if (a.Type == ActionType.Service)
        {
            var st = _sys.GetServiceStartType(a.Service!);
            return new OriginalValue { Target = a.Target, Type = a.Type, Existed = st is not null, Data = st };
        }
        if (a.Type != ActionType.Registry)
        {
            var v = _sys.GetSetting(a.Type, a.Key!);
            return new OriginalValue { Target = a.Target, Type = a.Type, Existed = v is not null, Data = v };
        }
        var cur = _sys.ReadValue(a.Path!, a.Name!);
        return new OriginalValue { Target = a.Target, Type = a.Type, Existed = cur is not null, Kind = cur?.Kind, Data = cur?.Data };
    }

    private void Perform(TweakAction a)
    {
        if (a.Type == ActionType.Service) { _sys.SetServiceStartType(a.Service!, a.StartType!); return; }
        if (a.Type != ActionType.Registry) { _sys.SetSetting(a.Type, a.Key!, TargetData(a)); return; }
        if (a.Kind == "Delete") _sys.DeleteValue(a.Path!, a.Name!);
        else _sys.WriteValue(a.Path!, a.Name!, a.Kind!, TargetData(a));
    }

    /// <summary>A setting that cannot be read (driver problem, missing tool) counts as "not in place" instead of failing the page.</summary>
    private bool Matches(TweakAction a)
    {
        try { return MatchesCore(a); } catch { return false; }
    }

    private bool MatchesCore(TweakAction a)
    {
        if (a.Type == ActionType.Service) return string.Equals(_sys.GetServiceStartType(a.Service!), a.StartType, StringComparison.OrdinalIgnoreCase);
        if (a.Type != ActionType.Registry) return string.Equals(_sys.GetSetting(a.Type, a.Key!), TargetData(a), StringComparison.OrdinalIgnoreCase);
        var cur = _sys.ReadValue(a.Path!, a.Name!);
        if (a.Kind == "Delete") return cur is null;
        return cur is not null && string.Equals(cur.Kind, a.Kind, StringComparison.OrdinalIgnoreCase) && cur.Data == TargetData(a);
    }

    private void Revert(OriginalValue o, TweakAction a)
    {
        if (a.Type == ActionType.Service)
        {
            if (o.Existed && o.Data is not null) _sys.SetServiceStartType(a.Service!, o.Data);
            return;
        }
        if (a.Type != ActionType.Registry)
        {
            if (o.Existed && o.Data is not null) _sys.SetSetting(a.Type, a.Key!, o.Data);
            else _sys.ResetSetting(a.Type, a.Key!);
            return;
        }
        if (!o.Existed) _sys.DeleteValue(a.Path!, a.Name!);
        else _sys.WriteValue(a.Path!, a.Name!, o.Kind!, o.Data ?? "");
    }

    private static TweakAction ActionFor(TweakDefinition t, OriginalValue o) =>
        t.Actions.First(a => string.Equals(a.Target, o.Target, StringComparison.OrdinalIgnoreCase));

    private void RefreshSession(TweakDefinition t)
    {
        if (t.Refresh is null) return;
        try { _sys.Refresh(t.Refresh); } catch { /* the value is stored; it applies at next sign-in */ }
    }

    /// <summary>True when every action already matches its target value.</summary>
    public bool IsInTargetState(string id) => Get(id).Actions.All(Matches);

    // ---------- compatibility ----------

    public Evaluation Evaluate(string id)
    {
        var t = Get(id);
        if (t.Retired) return new(Compatibility.Unsupported, "OUROBOROS no longer offers this change. If it is applied, you can still restore it.");
        var r = t.Requires;
        if (r.MinBuild is int min && _ctx.Build < min) return new(Compatibility.Unsupported, $"Needs Windows build {min} or newer (this PC: {_ctx.Build}).");
        if (r.MaxBuild is int max && _ctx.Build > max) return new(Compatibility.Unsupported, $"Only for Windows builds up to {max} (this PC: {_ctx.Build}).");
        if (r.CpuVendors.Length > 0 && !r.CpuVendors.Contains(_ctx.CpuVendor, StringComparer.OrdinalIgnoreCase))
            return new(Compatibility.Unsupported, $"Only for {string.Join("/", r.CpuVendors)} processors (this PC: {_ctx.CpuVendor}).");
        if (r.GpuVendors.Length > 0 && !r.GpuVendors.Any(v => _ctx.GpuVendors.Contains(v, StringComparer.OrdinalIgnoreCase)))
            return new(Compatibility.NotDetected, $"No {string.Join("/", r.GpuVendors)} graphics card detected.");
        foreach (var s in r.Services.Concat(t.Actions.Where(a => a.Type == ActionType.Service).Select(a => a.Service!)))
            if (_sys.GetServiceStartType(s) is null) return new(Compatibility.NotDetected, $"Service '{s}' does not exist on this system.");
        foreach (var a in t.Actions.Where(a => a.Type is not (ActionType.Registry or ActionType.Service)))
            if (!_sys.IsAvailable(a.Type, a.Key!)) return new(Compatibility.NotDetected, a.Type switch
            {
                ActionType.NvidiaDrs => "The NVIDIA driver API is not available (no NVIDIA driver installed).",
                ActionType.Device => "The device is not present.",
                ActionType.Display => "The display output is not active.",
                _ => "This power setting does not exist on this system."
            });
        foreach (var k in r.RegistryKeys)
            if (!_sys.KeyExists(k)) return new(Compatibility.NotDetected, $"Required component is missing ({k}).");
        if (r.RequiresWiredActive && !_ctx.WiredActive)
            return new(Compatibility.Unsupported, "Needs an active Ethernet connection, so the only network connection is never disabled.");

        foreach (var dep in t.DependsOn)
            if (TryGet(dep) is null) return new(Compatibility.BlockedByDependency, $"Depends on unknown tweak '{dep}'.");
            else if (!IsApplied(dep)) return new(Compatibility.BlockedByDependency, $"Apply \"{Get(dep).Name}\" first.");
        if (FindConflict(t, _applied.Keys) is { } c) return new(Compatibility.BlockedByConflict, c);

        if (t.Evidence == Evidence.Experimental) return new(Compatibility.Experimental, "Compatible, but the benefit is not proven.");
        if (r.CpuVendors.Length > 0 || r.GpuVendors.Length > 0) return new(Compatibility.HardwareSpecific, $"Matches this PC's {string.Join("/", r.CpuVendors.Concat(r.GpuVendors))} hardware.");
        return new(Compatibility.Compatible, "All requirements are met on this PC.");
    }

    public static bool IsApplicable(Compatibility c) =>
        c is Compatibility.Compatible or Compatibility.HardwareSpecific or Compatibility.Experimental;

    /// <summary>Explicit conflicts in either direction, plus any other tweak that writes the same target.</summary>
    public string? FindConflict(TweakDefinition t, IEnumerable<string> otherIds)
    {
        foreach (var oid in otherIds)
        {
            if (string.Equals(oid, t.Id, StringComparison.OrdinalIgnoreCase) || TryGet(oid) is not { } o) continue;
            if (t.ConflictsWith.Contains(o.Id, StringComparer.OrdinalIgnoreCase) || o.ConflictsWith.Contains(t.Id, StringComparer.OrdinalIgnoreCase))
                return $"Conflicts with \"{o.Name}\". Restore that tweak first.";
            var shared = t.Actions.Select(a => a.Target).Intersect(o.Actions.Select(a => a.Target), StringComparer.OrdinalIgnoreCase).FirstOrDefault();
            if (shared is not null)
                return $"\"{o.Name}\" already changes {shared}. Two tweaks on one setting cannot both be restored safely.";
        }
        return null;
    }

    // ---------- planning ----------

    /// <summary>Resolves dependencies in order and blocks conflicts across the whole selection (spec 19).</summary>
    public ApplyPlan Plan(IEnumerable<string> ids)
    {
        var ordered = new List<TweakDefinition>();
        var blocked = new List<(TweakDefinition, string)>();
        var visiting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        bool Visit(TweakDefinition t, out string? why)
        {
            why = null;
            if (IsApplied(t.Id) || ordered.Contains(t)) return true;
            if (!visiting.Add(t.Id)) { why = $"Circular dependency at {t.Id}."; return false; }
            foreach (var d in t.DependsOn)
            {
                if (TryGet(d) is not { } dt) { why = $"Unknown dependency '{d}'."; return false; }
                if (!Visit(dt, out why)) { why = $"Dependency \"{dt.Name}\": {why}"; return false; }
            }
            var ev = EvaluateIgnoringDeps(t);
            if (!IsApplicable(ev.State)) { why = ev.Reason; return false; }
            if (FindConflict(t, _applied.Keys.Concat(ordered.Select(o => o.Id))) is { } c) { why = c; return false; }
            ordered.Add(t);
            visiting.Remove(t.Id);
            return true;
        }

        foreach (var id in ids.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var t = Get(id);
            var mark = ordered.Count;
            if (!Visit(t, out var why))
            {
                ordered.RemoveRange(mark, ordered.Count - mark); // drop half-added dependency chain
                visiting.Clear();
                blocked.Add((t, why ?? "Blocked."));
            }
        }
        return new(ordered, blocked);
    }

    private Evaluation EvaluateIgnoringDeps(TweakDefinition t)
    {
        var e = Evaluate(t.Id);
        return e.State is Compatibility.BlockedByDependency or Compatibility.BlockedByConflict
            ? new(t.Evidence == Evidence.Experimental ? Compatibility.Experimental : Compatibility.Compatible, "")
            : e;
    }

    // ---------- apply / restore ----------

    /// <summary>Takes in changes another OUROBOROS process saved, so saving here never drops its records.</summary>
    private void Sync() => _applied = _store.LoadApplied();

    public void Apply(string id)
    {
        Sync();
        var t = Get(id);
        if (IsApplied(id)) throw new TweakException($"\"{t.Name}\" is already applied.");
        var ev = Evaluate(id);
        if (!IsApplicable(ev.State)) throw new TweakException($"\"{t.Name}\" cannot be applied: {ev.Reason}");

        var originals = t.Actions.Select(Capture).ToList();
        _store.WriteJournal(new PendingJournal { Operation = "apply", Subject = t.Id, Originals = originals });
        var done = new List<(TweakAction, OriginalValue)>();
        try
        {
            for (int i = 0; i < t.Actions.Count; i++)
            {
                done.Add((t.Actions[i], originals[i])); // before writing: a write that fails halfway is undone too
                Perform(t.Actions[i]);
            }
            var failed = t.Actions.FirstOrDefault(a => !Matches(a));
            if (failed is not null) throw new TweakException($"Verification failed for {failed.Target}. Windows or a policy may block this change.");
        }
        catch (Exception e)
        {
            var rollbackErrors = new List<string>();
            foreach (var (a, o) in Enumerable.Reverse(done))
                try { Revert(o, a); } catch (Exception re) { rollbackErrors.Add($"{a.Target}: {re.Message}"); }
            _sys.Flush(originals.Select(o => o.Target));
            _store.ClearJournal();
            _store.AppendHistory("apply-failed", t.Id, e.Message);
            var msg = $"\"{t.Name}\" was not applied: {e.Message}" +
                      (rollbackErrors.Count > 0 ? $" Rollback problems: {string.Join("; ", rollbackErrors)}" : " All changes were rolled back.");
            throw new TweakException(msg, e);
        }

        RefreshSession(t);
        _applied[t.Id] = new AppliedTweak { Id = t.Id, AppliedAtUtc = DateTime.UtcNow, Originals = originals };
        _store.SaveApplied(_applied);
        _store.ClearJournal();
        _store.AppendHistory("apply", t.Id, t.Name);
    }

    /// <summary>Applied tweaks that something else applied after it depends on.</summary>
    public List<TweakDefinition> AppliedDependents(string id) =>
        AppliedDefinitions.Where(t => t.DependsOn.Contains(id, StringComparer.OrdinalIgnoreCase)).ToList();

    public void Restore(string id)
    {
        Sync();
        if (!_applied.TryGetValue(id, out var rec)) throw new TweakException("This tweak is not applied, so there is nothing to restore.");
        var t = Get(id);
        var deps = AppliedDependents(id);
        if (deps.Count > 0)
            throw new TweakException($"Restore {string.Join(", ", deps.Select(d => $"\"{d.Name}\""))} first: they depend on \"{t.Name}\".");

        _store.WriteJournal(new PendingJournal { Operation = "restore", Subject = id, Originals = rec.Originals });
        var errors = new List<string>();
        foreach (var o in Enumerable.Reverse(rec.Originals))
            try { Revert(o, ActionFor(t, o)); } catch (Exception e) { errors.Add($"{o.Target}: {e.Message}"); }
        if (errors.Count > 0)
        {
            // Keep the record so the user can retry; the journal stays for crash recovery.
            _store.AppendHistory("restore-failed", id, string.Join("; ", errors));
            throw new TweakException($"\"{t.Name}\" was only partly restored: {string.Join("; ", errors)}");
        }
        RefreshSession(t);
        _sys.Flush(rec.Originals.Select(o => o.Target)); // before the originals are forgotten
        _applied.Remove(id);
        _store.SaveApplied(_applied);
        _store.ClearJournal();
        _store.AppendHistory("restore", id, t.Name);
    }

    /// <summary>Restores in reverse apply order so dependents go first. Returns errors, never throws midway.</summary>
    public List<string> RestoreAll(IEnumerable<string>? ids = null)
    {
        Sync();
        var set = (ids ?? _applied.Keys).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var errors = new List<string>();
        foreach (var rec in _applied.Values.Where(a => set.Contains(a.Id)).OrderByDescending(a => a.AppliedAtUtc).ToList())
            try { Restore(rec.Id); } catch (Exception e) { errors.Add(e.Message); }
        return errors;
    }

    /// <summary>Spec 0.10: applied tweaks that no longer match (for example, reverted by a Windows update).</summary>
    public List<TweakDefinition> FindReverted() =>
        AppliedDefinitions.Where(t => !t.Actions.All(a => Matches(a) || Absent(a))).ToList();

    /// <summary>The device or driver is not there right now (unplugged, uninstalled): nothing was reverted.</summary>
    private bool Absent(TweakAction a) => a.Type is not (ActionType.Registry or ActionType.Service) && !_sys.IsAvailable(a.Type, a.Key!);

    /// <summary>Re-applies the target values of an applied tweak that Windows reverted, keeping the original snapshot.</summary>
    public void Reapply(string id)
    {
        Sync();
        var t = Get(id);
        if (!IsApplied(id)) throw new TweakException("Only applied tweaks can be reapplied.");
        foreach (var a in t.Actions) Perform(a);
        RefreshSession(t);
        if (!t.Actions.All(Matches)) throw new TweakException($"\"{t.Name}\" was reverted again immediately. A policy or Windows component is enforcing the original value.");
        _store.AppendHistory("reapply", id, t.Name);
    }

    /// <summary>Spec 0.11: an unfinished journal means a crash during a change. Undo it from the captured originals.</summary>
    public string? RecoverJournal()
    {
        var j = _store.ReadJournal();
        if (j is null) return null;
        Sync();
        if (j.Operation is "apply" or "restore" && TryGet(j.Subject) is { } t)
        {
            var errors = new List<string>();
            if (j.Operation == "apply")
            {
                foreach (var o in Enumerable.Reverse(j.Originals))
                    try { Revert(o, ActionFor(t, o)); } catch (Exception e) { errors.Add(e.Message); }
                if (errors.Count == 0) _applied.Remove(t.Id);
                else _applied[t.Id] = new AppliedTweak { Id = t.Id, AppliedAtUtc = j.StartedUtc, Originals = j.Originals }; // keep the originals so Restore can retry
            }
            else
            {
                foreach (var o in Enumerable.Reverse(j.Originals))
                    try { Revert(o, ActionFor(t, o)); } catch (Exception e) { errors.Add(e.Message); }
                if (errors.Count == 0) _applied.Remove(t.Id);
            }
            _sys.Flush(j.Originals.Select(o => o.Target));
            _store.SaveApplied(_applied);
            _store.ClearJournal();
            _store.AppendHistory("journal-recovered", t.Id, errors.Count == 0 ? "Original values restored" : string.Join("; ", errors));
            return errors.Count == 0 ? $"Restored original values for \"{t.Name}\"." : $"Partly restored \"{t.Name}\": {string.Join("; ", errors)}";
        }
        _store.ClearJournal();
        return $"Discarded an unfinished {j.Operation} journal for '{j.Subject}' that does not match a known tweak.";
    }

    public PendingJournal? PendingJournal => _store.ReadJournal();
}
