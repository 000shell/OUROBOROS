using System.Text.Json;
using Ouroboros.Core.Cleanup;
using Ouroboros.Core.Detection;
using Ouroboros.Core.Engine;
using Ouroboros.Core.Hardware;
using Ouroboros.Core.Platform;
using Ouroboros.Core.Services;
using Ouroboros.Core.Startup;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.Core.Tests;

/// <summary>What happens on PCs and in moments that are not the happy path.</summary>
public sealed class RobustnessTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ouro-rob-" + Guid.NewGuid().ToString("N"));
    private readonly FakeSystem _sys = new();
    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    private static TweakDefinition Reg(string id, string name) => new()
    {
        Id = id, Name = id, Category = "T", Description = "d", Technical = "t",
        Actions = [new TweakAction { Type = ActionType.Registry, Path = @"HKCU\Software\T", Name = name, Kind = "DWord", Value = JsonSerializer.SerializeToElement(1) }]
    };
    private TweakEngine Engine(IEnumerable<TweakDefinition> t, SystemContext? ctx = null) => new(t, _sys, new StateStore(_dir), ctx ?? new("Intel", ["NVIDIA"], 26100, true));

    [Fact]
    public void Two_open_instances_do_not_lose_each_others_records()
    {
        TweakDefinition[] db = [Reg("a", "A"), Reg("b", "B")];
        var one = Engine(db); var two = Engine(db);
        one.Apply("a");
        two.Apply("b");
        Assert.Equal(["a", "b"], new StateStore(_dir).LoadApplied().Keys.Order());
        Assert.Empty(one.RestoreAll());
        Assert.Empty(_sys.Reg);
        Assert.Empty(new StateStore(_dir).LoadApplied());
    }

    [Fact]
    public void Undone_values_are_on_disk_before_their_originals_are_forgotten()
    {
        var e = Engine([Reg("a", "A")]);
        e.Apply("a");
        var flushes = 0;
        _sys.OnFlush = targets =>
        {
            flushes++;
            Assert.Equal([@"HKCU\Software\T\A"], targets);
            Assert.False(_sys.Reg.ContainsKey(@"HKCU\Software\T\A"));            // already undone
            Assert.True(new StateStore(_dir).LoadApplied().ContainsKey("a"));     // still remembered
        };
        e.Restore("a");
        Assert.Equal(1, flushes);
        Assert.Empty(new StateStore(_dir).LoadApplied());
    }

    [Fact]
    public void Every_setting_that_lives_in_a_registry_hive_is_flushed()
    {
        foreach (var a in TweakRepository.LoadBuiltIn().SelectMany(t => t.Actions))
            Assert.True(LiveSystemAccess.HiveOf(a.Target) is not null || a.Type is ActionType.NvidiaDrs or ActionType.Display, a.Target);
        LiveSystemAccess.Instance.Flush([@"HKCU\Software\X\Y", @"HKLM\SOFTWARE\X\Y", "bcd:x", "service:x", "nvidia:x"]); // never throws, elevated or not
    }

    [Fact]
    public void Saving_waits_for_a_program_that_holds_the_file_for_a_moment()
    {
        TweakDefinition[] db = [Reg("a", "A"), Reg("b", "B")];
        var e = Engine(db);
        e.Apply("a");
        var held = new FileStream(Path.Combine(_dir, "applied.json"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var release = Task.Run(async () => { await Task.Delay(150); held.Dispose(); });
        e.Apply("b");
        release.Wait();
        Assert.True(Engine(db).IsApplied("b"));
    }

    [Theory, InlineData(""), InlineData("\0\0\0\0"), InlineData("{ not json")]
    public void Damaged_state_file_falls_back_to_the_previous_copy(string junk)
    {
        TweakDefinition[] db = [Reg("a", "A"), Reg("b", "B")];
        var e = Engine(db);
        e.Apply("a"); e.Apply("b");
        File.WriteAllText(Path.Combine(_dir, "applied.json"), junk);
        var after = Engine(db);
        Assert.True(after.IsApplied("a"));
        Assert.Single(Directory.GetFiles(_dir, "applied.json.damaged-*"));
        after.Restore("a");
        Assert.False(_sys.Reg.ContainsKey(@"HKCU\Software\T\A"));
    }

    [Fact]
    public void Damaged_journal_does_not_stop_the_app()
    {
        var e = Engine([Reg("a", "A")]);
        File.WriteAllText(Path.Combine(_dir, "journal", "pending.json"), "\0\0");
        Assert.Null(e.PendingJournal);
        Assert.Null(e.RecoverJournal());
    }

    [Fact]
    public void Power_loss_in_the_middle_of_a_change_is_undone()
    {
        TweakDefinition t = new()
        {
            Id = "m", Name = "m", Category = "T", Description = "d", Technical = "t",
            Actions = [Reg("x", "A").Actions[0], Reg("x", "B").Actions[0]]
        };
        _sys.Reg[@"HKCU\Software\T\A"] = new("String", "mine");
        var store = new StateStore(_dir);
        store.WriteJournal(new PendingJournal
        {
            Operation = "apply", Subject = "m",
            Originals = [new() { Target = @"HKCU\Software\T\A", Existed = true, Kind = "String", Data = "mine" }, new() { Target = @"HKCU\Software\T\B" }]
        });
        _sys.Reg[@"HKCU\Software\T\A"] = new("DWord", "1");
        var e = Engine([t]);
        Assert.NotNull(e.RecoverJournal());
        Assert.Equal(new RegValue("String", "mine"), _sys.Reg[@"HKCU\Software\T\A"]);
        Assert.False(e.IsApplied("m"));
        Assert.Null(e.PendingJournal);
    }

    [Fact]
    public void Failed_recovery_keeps_the_originals_for_another_try()
    {
        _sys.Reg[@"HKCU\Software\T\A"] = new("DWord", "1");
        new StateStore(_dir).WriteJournal(new PendingJournal { Operation = "apply", Subject = "a", Originals = [new() { Target = @"HKCU\Software\T\A", Existed = true, Kind = "DWord", Data = "7" }] });
        _sys.FailWrites.Add(@"HKCU\Software\T\A");
        var e = Engine([Reg("a", "A")]);
        e.RecoverJournal();
        Assert.True(e.IsApplied("a"));
        _sys.FailWrites.Clear();
        e.Restore("a");
        Assert.Equal("7", _sys.Reg[@"HKCU\Software\T\A"].Data);
    }

    [Fact]
    public void Retired_tweaks_cannot_be_applied_but_can_still_be_restored()
    {
        var all = TweakRepository.LoadBuiltIn();
        var retired = all.Where(t => t.Retired).ToList();
        Assert.Equal(5, retired.Count);
        Assert.DoesNotContain(all, t => !t.Retired && (t.IsSecurity || t.Category == "Security & Updates"));
        foreach (var t in retired)
        {
            foreach (var s in t.Requires.Services) _sys.Svc[s] = "Manual";
            Assert.Throws<TweakException>(() => Engine(all).Apply(t.Id));
            // As left behind by 0.4.0 or older.
            foreach (var a in t.Actions) _sys.Reg[a.Target] = new("DWord", a.Value!.Value.ToString());
            new StateStore(_dir).SaveApplied(new() { [t.Id] = new AppliedTweak { Id = t.Id, Originals = t.Actions.Select(a => new OriginalValue { Target = a.Target }).ToList() } });
            Engine(all).Restore(t.Id);
            Assert.All(t.Actions, a => Assert.False(_sys.Reg.ContainsKey(a.Target)));
        }
    }

    /// <summary>Other PCs: nothing throws, vendor-only tweaks stay away, and everything offered can be applied and undone.</summary>
    [Theory]
    [InlineData("AMD", "AMD", 19045)]
    [InlineData("AMD", "NVIDIA", 26100)]
    [InlineData("Intel", "Intel", 22631)]
    [InlineData("Intel", "", 17763)]
    [InlineData("Unknown", "Other", 22000)]
    public void Everything_offered_on_another_pc_applies_and_restores(string cpu, string gpu, int build)
    {
        var all = TweakRepository.LoadBuiltIn();
        foreach (var s in all.SelectMany(t => t.Actions).Where(a => a.Type == ActionType.Service)) _sys.Svc[s.Service!] = "Automatic";
        foreach (var a in all.SelectMany(t => t.Actions).Where(a => a.Type == ActionType.Power)) _sys.Ext[$"Power:{a.Key}"] = "7";
        foreach (var a in all.SelectMany(t => t.Actions).Where(a => a.Type == ActionType.NvidiaDrs)) if (gpu != "NVIDIA") _sys.Unavailable.Add($"NvidiaDrs:{a.Key}");
        string Dump() => string.Join('\n', _sys.Reg.Select(r => $"{r.Key}={r.Value}").Concat(_sys.Svc.Select(r => $"{r.Key}={r.Value}")).Concat(_sys.Ext.Select(r => $"{r.Key}={r.Value}")).Order());
        var before = Dump();
        var e = Engine(all, new(cpu, gpu.Length > 0 ? [gpu] : [], build, false));
        var offered = all.Where(t => e.Evaluate(t.Id).State is not (Compatibility.Unsupported or Compatibility.NotDetected)).ToList();
        Assert.True(offered.Count > 50);
        if (gpu != "NVIDIA") Assert.DoesNotContain(offered, t => t.Id.StartsWith("nvidia."));
        foreach (var t in e.Plan(offered.Select(t => t.Id)).Ordered) e.Apply(t.Id);
        Assert.Empty(e.FindReverted());
        Assert.Empty(e.RestoreAll());
        Assert.Equal(before, Dump());
    }

    [Fact]
    public void Missing_services_and_power_settings_hide_the_tweak()
    {
        var all = TweakRepository.LoadBuiltIn();
        foreach (var a in all.SelectMany(t => t.Actions).Where(a => a.Type == ActionType.Power)) _sys.Unavailable.Add($"Power:{a.Key}");
        var e = Engine(all);
        Assert.Equal(Compatibility.NotDetected, e.Evaluate("cpu.sysmain.disabled").State);
        Assert.Equal(Compatibility.NotDetected, e.Evaluate("cpu.pcie-aspm.off").State);
    }

    [Theory]
    [InlineData("James", false), InlineData("Abby Smith", false), InlineData("Cameron", false), InlineData("Ghosts", false)]
    [InlineData("KernelOS11 25H2", true), InlineData("AtlasOS", false), InlineData("Atlas", true), InlineData("Windows by AME", true), InlineData("ReviOS 11", true)]
    public void Owner_names_are_not_mistaken_for_custom_builds(string owner, bool custom) => Assert.Equal(custom, WindowsDetector.NamesDistro(owner));

    [Fact]
    public void Cleanup_never_takes_a_whole_drive_or_profile_as_temp()
    {
        var root = Path.GetPathRoot(Environment.SystemDirectory)!;
        Assert.True(CleanupEngine.HoldsProtected(root));
        Assert.True(CleanupEngine.HoldsProtected(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)));
        Assert.False(CleanupEngine.HoldsProtected(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp")));
        Assert.Empty(CleanupEngine.ResolveRoots(new CleanupCategory { Id = "t", Name = "t", Contains = "", WhyItExists = "", AfterDeletion = "", Roots = [root] }));
    }

    [Fact]
    public void Ids_from_disk_cannot_reach_other_registry_keys_or_commands()
    {
        static string B(string s) => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(s)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        Assert.Null(StartupManager.FromId("startup:" + B(@"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Run|x|1")));
        var ok = StartupManager.FromId("startup:" + B(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run|My|App|0"));
        Assert.Equal("My|App", ok!.Actions[0].Name);
        Assert.Null(GeneratedTweaks.FromId("radio:" + B("Wi-Fi|USB\\VID_1\" /x \"|Disabled")));
        Assert.NotNull(GeneratedTweaks.FromId("radio:" + B(@"Wi-Fi|PCI\VEN_8086&DEV_2723&SUBSYS_00848086&REV_1A\4&2DB3ECDA&0&00E0|Disabled")));
        Assert.Null(ServiceManager.FromId("svc:WinDefend:Disabled"));
        Assert.Null(ServiceManager.FromId("svc:mpssvc:Manual"));
        Assert.NotNull(ServiceManager.FromId("svc:Fax:Disabled"));
    }

    [Theory, InlineData("Sim", "Yes"), InlineData("Não", "No"), InlineData("Ja", "Yes"), InlineData("Enhanced", "Enhanced"), InlineData("yes", "Yes")]
    public void Boot_values_are_read_in_any_language(string shown, string value) => Assert.Equal(value, BootConfig.Canonical(shown));

    [Fact]
    public void Imported_snapshots_can_only_touch_known_settings()
    {
        var store = new StateStore(_dir); var svc = new SnapshotService(_sys, store);
        string Write(string target) { var f = Path.Combine(_dir, "in.json"); File.WriteAllText(f, JsonSerializer.Serialize(new SystemSnapshot { Name = "n", Values = [new() { Target = target, Existed = true, Kind = "String", Data = "x" }] }, TweakJson.Options)); return f; }
        Assert.Throws<InvalidDataException>(() => svc.Import(Write(@"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Run\evil"), [@"HKCU\Software\T\A"]));
        Assert.Single(svc.Import(Write(@"HKCU\Software\T\A"), [@"HKCU\Software\T\A"]).Values);
    }
}
