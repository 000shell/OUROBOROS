using System.Text.Json;
using Ouroboros.Core.Cleanup;
using Ouroboros.Core.Engine;
using Ouroboros.Core.Platform;
using Ouroboros.Core.Services;
using Ouroboros.Core.Startup;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.Core.Tests;

internal sealed class FakeSystem : ISystemAccess
{
    public Dictionary<string, RegValue> Reg { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> Svc { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> FailWrites { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Targets whose writes "succeed" but do not stick (simulates a policy reverting the value).</summary>
    public HashSet<string> Ignore { get; } = new(StringComparer.OrdinalIgnoreCase);

    public RegValue? ReadValue(string path, string name) => Reg.GetValueOrDefault($@"{path}\{name}");
    public void WriteValue(string path, string name, string kind, string data)
    {
        var k = $@"{path}\{name}";
        if (FailWrites.Contains(k)) throw new UnauthorizedAccessException("denied");
        if (!Ignore.Contains(k)) Reg[k] = new RegValue(kind, data);
    }
    public void DeleteValue(string path, string name) => Reg.Remove($@"{path}\{name}");
    public bool KeyExists(string path) => Reg.Keys.Any(k => k.StartsWith(path + @"\", StringComparison.OrdinalIgnoreCase));
    public string? GetServiceStartType(string service) => Svc.GetValueOrDefault(service);
    public void SetServiceStartType(string service, string startType) => Svc[service] = startType;

    /// <summary>Extended settings keyed "Type:key". Missing key = not set; Unavailable = setting absent.</summary>
    public Dictionary<string, string> Ext { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Unavailable { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> Refreshed { get; } = [];
    public string? GetSetting(ActionType type, string key) => Ext.GetValueOrDefault($"{type}:{key}");
    public void SetSetting(ActionType type, string key, string data) => Ext[$"{type}:{key}"] = data;
    public void ResetSetting(ActionType type, string key) => Ext.Remove($"{type}:{key}");
    public bool IsAvailable(ActionType type, string key) => !Unavailable.Contains($"{type}:{key}");
    public void Refresh(string kind) => Refreshed.Add(kind);
    public Action<IReadOnlyList<string>>? OnFlush { get; set; }
    public void Flush(IEnumerable<string> targets) => OnFlush?.Invoke(targets.ToList());
}

public sealed class EngineTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ouro-test-" + Guid.NewGuid().ToString("N"));
    private readonly FakeSystem _sys = new();
    private static readonly SystemContext Ctx = new("Intel", ["NVIDIA"], 19045, true);

    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    private static TweakDefinition Reg(string id, string name, int value, string[]? deps = null, string[]? conflicts = null,
        TweakRequirements? req = null, Evidence ev = Evidence.Conditional) => new()
    {
        Id = id, Name = id, Category = "Test", Description = "d", Technical = "t", Evidence = ev,
        DependsOn = deps ?? [], ConflictsWith = conflicts ?? [], Requires = req ?? new(),
        Actions = [new TweakAction { Type = ActionType.Registry, Path = @"HKCU\Software\T", Name = name, Kind = "DWord", Value = JsonSerializer.SerializeToElement(value) }]
    };

    private TweakEngine Engine(params TweakDefinition[] t) => new(t, _sys, new StateStore(_dir), Ctx);

    private static TweakDefinition WithDefault(string clean, string value = "0") => new()
    {
        Id = "a", Name = "a", Category = "Test", Description = "d", Technical = "t", Evidence = Evidence.NotPerformance,
        Actions = [new TweakAction { Type = ActionType.Registry, Path = @"HKCU\Software\T", Name = "X", Kind = "String", Value = JsonSerializer.SerializeToElement(value), WindowsDefault = clean }]
    };

    [Theory]
    [InlineData("400", true)]
    [InlineData("400", false)]
    [InlineData("none", true)]
    public void A_value_that_was_there_before_can_only_go_to_the_windows_default(string clean, bool recorded)
    {
        const string x = @"HKCU\Software\T\X";
        _sys.Reg[x] = new RegValue("String", "0");
        var e = Engine(WithDefault(clean));
        if (recorded) e.Apply("a");
        Assert.True(e.IsAlreadyActive("a"));
        Assert.Empty(e.Undoable);
        e.UseWindowsDefault("a");
        Assert.Equal(clean == "none" ? null : clean, _sys.Reg.GetValueOrDefault(x)?.Data);
        Assert.False(e.IsApplied("a"));
        e.Apply("a");
        Assert.False(e.IsAlreadyActive("a"));   // now OUROBOROS changed it, so it can be undone
        Assert.Single(e.Undoable);
        e.Restore("a");
        Assert.Equal(clean == "none" ? null : clean, _sys.Reg.GetValueOrDefault(x)?.Data);
    }

    [Fact]
    public void Windows_default_that_does_not_stick_puts_the_value_back()
    {
        const string x = @"HKCU\Software\T\X";
        _sys.Reg[x] = new RegValue("String", "0");
        var e = Engine(WithDefault("400"));
        _sys.Ignore.Add(x);
        Assert.Throws<TweakException>(() => e.UseWindowsDefault("a"));
        Assert.Equal("0", _sys.Reg[x].Data);
        Assert.Null(e.PendingJournal);
    }

    [Fact]
    public void Apply_then_restore_returns_absent_value_to_absent()
    {
        var e = Engine(Reg("a", "X", 1));
        e.Apply("a");
        Assert.Equal("1", _sys.Reg[@"HKCU\Software\T\X"].Data);
        Assert.True(e.IsApplied("a"));
        e.Restore("a");
        Assert.False(_sys.Reg.ContainsKey(@"HKCU\Software\T\X"));
        Assert.False(e.IsApplied("a"));
    }

    [Fact]
    public void Retarget_and_reapply_change_the_value_but_keep_the_first_original()
    {
        _sys.Reg[@"HKCU\Software\T\X"] = new("DWord", "7");
        var e = Engine(Reg("a", "X", 1));
        e.Apply("a");
        e.Retarget("a", new Dictionary<string, string> { ["X"] = "5" });
        e.Reapply("a");
        Assert.Equal("5", _sys.Reg[@"HKCU\Software\T\X"].Data);
        Assert.True(e.IsInTargetState("a"));
        e.Restore("a");
        Assert.Equal("7", _sys.Reg[@"HKCU\Software\T\X"].Data);
    }

    [Fact]
    public void Applied_conflicts_are_found_from_both_sides_and_only_while_applied()
    {
        var e = Engine(Reg("a", "X", 1, conflicts: ["b"]), Reg("b", "Y", 1), Reg("c", "Z", 1));
        Assert.Empty(e.AppliedConflicts("a"));
        e.Apply("b");
        e.Apply("c");
        Assert.Equal(["b"], e.AppliedConflicts("a").Select(t => t.Id));
        e.Restore("b");
        e.Apply("a");
        Assert.Equal(["a"], e.AppliedConflicts("b").Select(t => t.Id));
    }

    [Fact]
    public void Restore_puts_back_original_value_and_kind()
    {
        _sys.Reg[@"HKCU\Software\T\X"] = new("String", "old");
        var e = Engine(Reg("a", "X", 1));
        e.Apply("a");
        e.Restore("a");
        Assert.Equal(new RegValue("String", "old"), _sys.Reg[@"HKCU\Software\T\X"]);
    }

    [Fact]
    public void Applied_state_survives_restart_of_the_app()
    {
        Engine(Reg("a", "X", 1)).Apply("a");
        var e2 = Engine(Reg("a", "X", 1));
        Assert.True(e2.IsApplied("a"));
        e2.Restore("a");
        Assert.False(_sys.Reg.ContainsKey(@"HKCU\Software\T\X"));
    }

    [Fact]
    public void Failed_write_rolls_back_earlier_actions()
    {
        var t = new TweakDefinition
        {
            Id = "multi", Name = "multi", Category = "T", Description = "d", Technical = "t",
            Actions =
            [
                new TweakAction { Type = ActionType.Registry, Path = @"HKCU\Software\T", Name = "A", Kind = "DWord", Value = JsonSerializer.SerializeToElement(1) },
                new TweakAction { Type = ActionType.Registry, Path = @"HKCU\Software\T", Name = "B", Kind = "DWord", Value = JsonSerializer.SerializeToElement(1) }
            ]
        };
        _sys.FailWrites.Add(@"HKCU\Software\T\B");
        var e = Engine(t);
        Assert.Throws<TweakException>(() => e.Apply("multi"));
        Assert.False(_sys.Reg.ContainsKey(@"HKCU\Software\T\A"));
        Assert.False(e.IsApplied("multi"));
        Assert.Null(new StateStore(_dir).ReadJournal());
    }

    [Fact]
    public void Value_that_does_not_stick_fails_verification_and_rolls_back()
    {
        _sys.Ignore.Add(@"HKCU\Software\T\X");
        var e = Engine(Reg("a", "X", 1));
        var ex = Assert.Throws<TweakException>(() => e.Apply("a"));
        Assert.Contains("Verification failed", ex.Message);
        Assert.False(e.IsApplied("a"));
    }

    [Fact]
    public void Dependency_must_be_applied_first_and_blocks_restore_order()
    {
        var e = Engine(Reg("base", "A", 1), Reg("top", "B", 1, deps: ["base"]));
        Assert.Equal(Compatibility.BlockedByDependency, e.Evaluate("top").State);
        var plan = e.Plan(["top"]);
        Assert.Equal(["base", "top"], plan.Ordered.Select(t => t.Id));
        foreach (var t in plan.Ordered) e.Apply(t.Id);
        Assert.Throws<TweakException>(() => e.Restore("base"));
        Assert.Empty(e.RestoreAll());
        Assert.Empty(e.Applied);
    }

    [Fact]
    public void Explicit_conflict_blocks_in_both_directions()
    {
        var e = Engine(Reg("a", "A", 1, conflicts: ["b"]), Reg("b", "B", 1));
        e.Apply("b");
        Assert.Equal(Compatibility.BlockedByConflict, e.Evaluate("a").State);
        var plan = e.Plan(["a"]);
        Assert.Single(plan.Blocked);
    }

    [Fact]
    public void Two_tweaks_on_the_same_value_conflict_automatically()
    {
        var e = Engine(Reg("a", "Same", 1), Reg("b", "Same", 2));
        e.Apply("a");
        Assert.Equal(Compatibility.BlockedByConflict, e.Evaluate("b").State);
        e.Restore("a");
        var p = e.Plan(["a", "b"]);
        Assert.Single(p.Ordered);
        Assert.Single(p.Blocked);
    }

    [Fact]
    public void Hardware_requirements_filter_compatibility()
    {
        var e = Engine(
            Reg("amd", "A", 1, req: new TweakRequirements { CpuVendors = ["AMD"] }),
            Reg("nv", "B", 1, req: new TweakRequirements { GpuVendors = ["NVIDIA"] }),
            Reg("radeon", "C", 1, req: new TweakRequirements { GpuVendors = ["AMD"] }),
            Reg("w11", "D", 1, req: new TweakRequirements { MinBuild = 22000 }),
            Reg("svc", "E", 1, req: new TweakRequirements { Services = ["Missing"] }),
            Reg("exp", "F", 1, ev: Evidence.Experimental));
        Assert.Equal(Compatibility.Unsupported, e.Evaluate("amd").State);
        Assert.Equal(Compatibility.HardwareSpecific, e.Evaluate("nv").State);
        Assert.Equal(Compatibility.NotDetected, e.Evaluate("radeon").State);
        Assert.Equal(Compatibility.Unsupported, e.Evaluate("w11").State);
        Assert.Equal(Compatibility.NotDetected, e.Evaluate("svc").State);
        Assert.Equal(Compatibility.Experimental, e.Evaluate("exp").State);
        Assert.Throws<TweakException>(() => e.Apply("amd"));
    }

    [Fact]
    public void Reverted_by_windows_is_detected_and_reapply_is_explicit()
    {
        var e = Engine(Reg("a", "X", 1));
        e.Apply("a");
        _sys.Reg[@"HKCU\Software\T\X"] = new("DWord", "0"); // "Windows update" puts it back
        Assert.Single(e.FindReverted());
        e.Reapply("a");
        Assert.Empty(e.FindReverted());
    }

    [Fact]
    public void Interrupted_apply_is_recovered_from_journal()
    {
        _sys.Reg[@"HKCU\Software\T\X"] = new("DWord", "5");
        var store = new StateStore(_dir);
        store.WriteJournal(new PendingJournal
        {
            Operation = "apply", Subject = "a",
            Originals = [new OriginalValue { Target = @"HKCU\Software\T\X", Type = ActionType.Registry, Existed = true, Kind = "DWord", Data = "5" }]
        });
        _sys.Reg[@"HKCU\Software\T\X"] = new("DWord", "1"); // crash happened after the write
        var e = Engine(Reg("a", "X", 1));
        Assert.NotNull(e.PendingJournal);
        Assert.NotNull(e.RecoverJournal());
        Assert.Equal("5", _sys.Reg[@"HKCU\Software\T\X"].Data);
        Assert.Null(e.PendingJournal);
    }

    [Fact]
    public void Service_tweak_round_trip_through_generated_definition()
    {
        _sys.Svc["SysMain"] = "Automatic";
        var e = Engine();
        e.Resolver = ServiceManager.FromId;
        var id = ServiceManager.Id("SysMain", "Disabled");
        e.Apply(id);
        Assert.Equal("Disabled", _sys.Svc["SysMain"]);
        var e2 = Engine();
        e2.Resolver = ServiceManager.FromId;
        e2.Restore(id);
        Assert.Equal("Automatic", _sys.Svc["SysMain"]);
    }

    private static TweakDefinition Ext(string id, ActionType type, string key, object value, string? refresh = null, string[]? gpu = null) => new()
    {
        Id = id, Name = id, Category = "T", Description = "d", Technical = "t", Refresh = refresh,
        Requires = new TweakRequirements { GpuVendors = gpu ?? [] },
        Actions = [new TweakAction { Type = type, Key = key, Value = JsonSerializer.SerializeToElement(value) }]
    };

    [Fact]
    public void Nvidia_setting_that_was_driver_default_is_reset_not_overwritten()
    {
        var e = Engine(Ext("nv", ActionType.NvidiaDrs, "0x1057EB71", 1, gpu: ["NVIDIA"]));
        e.Apply("nv");
        Assert.Equal("1", _sys.Ext["NvidiaDrs:0x1057EB71"]);
        e.Restore("nv");
        Assert.False(_sys.Ext.ContainsKey("NvidiaDrs:0x1057EB71")); // back to "not set", i.e. driver default
    }

    [Fact]
    public void Nvidia_setting_with_user_value_gets_that_value_back()
    {
        _sys.Ext["NvidiaDrs:0x1057EB71"] = "5";
        var e = Engine(Ext("nv", ActionType.NvidiaDrs, "0x1057EB71", 1, gpu: ["NVIDIA"]));
        e.Apply("nv");
        e.Restore("nv");
        Assert.Equal("5", _sys.Ext["NvidiaDrs:0x1057EB71"]);
    }

    [Fact]
    public void Power_setting_round_trip_and_unavailable_setting_is_not_detected()
    {
        const string key = "2a737441-1930-4402-8d77-b2bebba308a3/48e6b7a6-50f5-4782-a5d4-53bb8f07e226/ac";
        _sys.Ext[$"Power:{key}"] = "1";
        var e = Engine(Ext("usb", ActionType.Power, key, 0), Ext("gone", ActionType.Power, "x", 0));
        _sys.Unavailable.Add("Power:x");
        e.Apply("usb");
        Assert.Equal("0", _sys.Ext[$"Power:{key}"]);
        e.Restore("usb");
        Assert.Equal("1", _sys.Ext[$"Power:{key}"]);
        Assert.Equal(Compatibility.NotDetected, e.Evaluate("gone").State);
    }

    [Fact]
    public void Input_tweaks_refresh_the_session_on_apply_and_restore()
    {
        var e = Engine(new TweakDefinition
        {
            Id = "m", Name = "m", Category = "T", Description = "d", Technical = "t", Refresh = "mouse",
            Actions = [new TweakAction { Type = ActionType.Registry, Path = @"HKCU\Control Panel\Mouse", Name = "MouseSpeed", Kind = "String", Value = JsonSerializer.SerializeToElement("0") }]
        });
        e.Apply("m");
        e.Restore("m");
        Assert.Equal(["mouse", "mouse"], _sys.Refreshed);
    }

    [Fact]
    public void Validation_requires_nvidia_gpu_for_drs_and_well_formed_power_keys()
    {
        var errs = TweakRepository.Validate([Ext("a", ActionType.NvidiaDrs, "0x1", 1), Ext("b", ActionType.Power, "bad", 1)]);
        Assert.Contains(errs, x => x.Contains("NVIDIA GPU"));
        Assert.Contains(errs, x => x.Contains("power key"));
    }

    [Fact]
    public void Protected_services_cannot_be_disabled()
    {
        Assert.NotNull(ServiceManager.BlockReason("RpcSs", "Disabled"));
        Assert.Null(ServiceManager.BlockReason("Fax", "Disabled"));
    }

    [Fact]
    public void Startup_toggle_round_trip()
    {
        var entry = new StartupEntry("App", "\"C:\\a.exe\"", "C:\\a.exe", "X", "HKCU Run",
            @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run", true, false);
        var id = StartupManager.Id(entry, enable: false);
        var def = StartupManager.FromId(id)!;
        Assert.False(def.RequiresAdmin);
        var e = Engine();
        e.Resolver = StartupManager.FromId;
        e.Apply(id);
        Assert.StartsWith("03", _sys.Reg[$@"{entry.ApprovedPath}\App"].Data);
        e.Restore(id);
        Assert.False(_sys.Reg.ContainsKey($@"{entry.ApprovedPath}\App"));
    }

    [Theory]
    [InlineData("\"C:\\Program Files\\App\\app.exe\" --min", "C:\\Program Files\\App\\app.exe")]
    [InlineData("C:\\Tools\\x.exe /s", "C:\\Tools\\x.exe")]
    public void Startup_command_parsing(string cmd, string exe) => Assert.Equal(exe, StartupManager.ExtractExecutable(cmd));

    [Fact]
    public void Built_in_database_loads_and_validates()
    {
        var all = TweakRepository.LoadBuiltIn();
        Assert.True(all.Count >= 20);
        Assert.Empty(TweakRepository.Validate(all));
        Assert.All(all.Where(t => t.Category == "Security & Updates"), t => Assert.NotNull(t.SecurityWarning));
    }

    [Fact]
    public void Validation_rejects_repeated_functions()
    {
        Assert.Contains(TweakRepository.Validate([Reg("a", "N", 1), Reg("b", "n", 1)]), e => e.Contains("b: repeats a"));
        Assert.Contains(TweakRepository.Validate([Reg("a", "N", 1), Reg("b", "N", 2)]), e => e.Contains("b: repeats a"));
        Assert.Contains(TweakRepository.Validate([Reg("a", "N", 1), Reg("b", "N", 1, conflicts: ["a"])]), e => e.Contains("b: repeats a"));
        Assert.DoesNotContain(TweakRepository.Validate([Reg("a", "N", 1), Reg("b", "N", 2, conflicts: ["a"])]), e => e.Contains("repeats"));
    }

    public static TheoryData<string> BuiltInIds() => new(TweakRepository.LoadBuiltIn().Where(t => !t.Retired).Select(t => t.Id));

    /// <summary>Every built-in tweak: apply reaches the target, restore removes every trace on a system where nothing was set.</summary>
    [Theory, MemberData(nameof(BuiltInIds))]
    public void Every_built_in_tweak_applies_and_restores(string id)
    {
        var all = TweakRepository.LoadBuiltIn();
        var t = all.First(x => x.Id == id);
        foreach (var s in t.Requires.Services) _sys.Svc[s] = "Manual";
        foreach (var k in t.Requires.RegistryKeys) _sys.Reg[k + @"\present"] = new("String", "1");
        foreach (var a in t.Actions) if (a.Type == ActionType.Service) _sys.Svc[a.Service!] = "Manual"; else if (a.Type == ActionType.Power) _sys.Ext[$"Power:{a.Key}"] = "7";
        var before = Dump();
        var e = new TweakEngine(all, _sys, new StateStore(_dir), new SystemContext("Intel", ["NVIDIA"], t.Requires.MaxBuild ?? 26200, true, "Enterprise"));
        var plan = e.Plan([id]);   // includes what it depends on
        Assert.Empty(plan.Blocked);
        foreach (var step in plan.Ordered) e.Apply(step.Id);
        Assert.True(e.IsInTargetState(id));
        Assert.NotEqual(before, Dump());
        Assert.Empty(e.RestoreAll());
        Assert.Equal(before, Dump());

        string Dump() => string.Join('\n', _sys.Reg.Select(r => $"{r.Key}={r.Value}").Concat(_sys.Svc.Select(r => $"{r.Key}={r.Value}")).Concat(_sys.Ext.Select(r => $"{r.Key}={r.Value}")).Order());
    }

    [Fact]
    public void Validation_rejects_bad_tweaks()
    {
        var bad = new TweakDefinition
        {
            Id = "x", Name = "x", Category = "T", Description = "d", Technical = "t", Evidence = Evidence.PerformanceVerified,
            DependsOn = ["nope"],
            Actions = [new TweakAction { Type = ActionType.Registry, Path = @"HKCR\x", Name = "n", Kind = "Weird" }]
        };
        var errs = TweakRepository.Validate([bad]);
        Assert.Contains(errs, e => e.Contains("only HKLM and HKCU"));
        Assert.Contains(errs, e => e.Contains("bad kind"));
        Assert.Contains(errs, e => e.Contains("unknown tweak"));
        Assert.Contains(errs, e => e.Contains("verified without references"));
    }

    [Fact]
    public void Snapshot_capture_diff_and_restore()
    {
        _sys.Reg[@"HKCU\Software\T\X"] = new("DWord", "7");
        _sys.Svc["Fax"] = "Manual";
        var store = new StateStore(_dir);
        var snaps = new SnapshotService(_sys, store);
        var s = snaps.Capture("before", [Reg("a", "X", 1), Reg("b", "Y", 1)], ["Fax"]);
        _sys.Reg[@"HKCU\Software\T\X"] = new("DWord", "1");
        _sys.Reg[@"HKCU\Software\T\Y"] = new("DWord", "1");
        _sys.Svc["Fax"] = "Disabled";
        Assert.Equal(3, snaps.Diff(s).Count);
        Assert.Empty(snaps.RestoreValues(snaps.Diff(s).Select(d => d.Saved)));
        Assert.Empty(snaps.Diff(s));
        Assert.False(_sys.Reg.ContainsKey(@"HKCU\Software\T\Y"));
        Assert.Single(snaps.List());
    }
}

public sealed class CleanupTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ouro-clean-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    [Fact]
    public void Scan_previews_and_delete_respects_exclusions_and_age()
    {
        Directory.CreateDirectory(Path.Combine(_dir, "sub"));
        var old1 = Path.Combine(_dir, "old1.tmp");
        var old2 = Path.Combine(_dir, "sub", "old2.tmp");
        var fresh = Path.Combine(_dir, "fresh.tmp");
        foreach (var f in new[] { old1, old2, fresh }) File.WriteAllText(f, "data");
        File.SetLastWriteTime(old1, DateTime.Now.AddDays(-3));
        File.SetLastWriteTime(old2, DateTime.Now.AddDays(-3));
        var cat = new CleanupCategory
        {
            Id = "t", Name = "t", Contains = "", WhyItExists = "", AfterDeletion = "", Roots = [_dir], MinAge = TimeSpan.FromHours(24)
        };
        var scan = CleanupEngine.Scan(cat);
        Assert.Equal(2, scan.Files.Count);
        var r = CleanupEngine.Delete(scan, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { old2 });
        Assert.Equal(1, r.Deleted);
        Assert.Equal(1, r.SkippedExcluded);
        Assert.False(File.Exists(old1));
        Assert.True(File.Exists(old2));
        Assert.True(File.Exists(fresh));
    }

    [Fact]
    public void Delete_refuses_files_outside_scanned_roots()
    {
        Directory.CreateDirectory(_dir);
        var outside = Path.Combine(Path.GetTempPath(), "ouro-outside-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllText(outside, "keep");
        try
        {
            var cat = new CleanupCategory { Id = "t", Name = "t", Contains = "", WhyItExists = "", AfterDeletion = "", Roots = [_dir] };
            var scan = CleanupEngine.Scan(cat);
            scan.Files.Add(new CleanupFile(outside, 4, DateTime.Now.AddDays(-9))); // tampered preview
            var r = CleanupEngine.Delete(scan, new HashSet<string>());
            Assert.True(File.Exists(outside));
            Assert.Single(r.Errors);
        }
        finally { File.Delete(outside); }
    }

    [Fact]
    public void Protected_folders_cannot_be_added()
    {
        Assert.NotNull(CleanupEngine.CustomFolderProblem(Environment.GetFolderPath(Environment.SpecialFolder.Windows)));
        Assert.NotNull(CleanupEngine.CustomFolderProblem(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)));
        Assert.NotNull(CleanupEngine.CustomFolderProblem(@"C:\"));
        Assert.NotNull(CleanupEngine.CustomFolderProblem(Environment.GetFolderPath(Environment.SpecialFolder.System)));
        Directory.CreateDirectory(_dir);
        Assert.Null(CleanupEngine.CustomFolderProblem(_dir));
    }

    [Fact]
    public void Every_category_root_resolves_inside_safe_locations()
    {
        foreach (var c in CleanupEngine.Categories.Where(c => !c.IsRecycleBin))
            foreach (var root in CleanupEngine.ResolveRoots(c))
                Assert.Null(CleanupEngine.CustomFolderProblem(root) is { } p && p.Contains("is a protected folder") ? p : null);
    }
}
