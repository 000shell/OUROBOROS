using System.Text.Json;
using Microsoft.Win32;
using Ouroboros.Core.Apps;
using Ouroboros.Core.Detection;
using Ouroboros.Core.Engine;
using Ouroboros.Core.Platform;
using Ouroboros.Core.Services;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.Core.Tests;

/// <summary>Moving to a newer OUROBOROS, profiles, app list, laptops and the signed-in user.</summary>
public sealed class UpgradeAndProfileTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ouro-up-" + Guid.NewGuid().ToString("N"));
    private readonly FakeSystem _sys = new();
    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    private static TweakDefinition Def(string id, params string[] names) => new()
    {
        Id = id, Name = id, Category = "T", Description = "d", Technical = "t",
        Actions = names.Select(n => new TweakAction { Type = ActionType.Registry, Path = @"HKCU\Software\T", Name = n, Kind = "DWord", Value = JsonSerializer.SerializeToElement(1) }).ToList()
    };
    private TweakEngine Engine(params TweakDefinition[] t) => new(t, _sys, new StateStore(_dir), new("Intel", ["NVIDIA"], 26200, true));
    private const string K = @"HKCU\Software\T\";

    [Fact]
    public void A_tweak_that_gained_settings_is_not_reverted_and_updates_with_its_own_originals()
    {
        _sys.Reg[K + "A"] = new("DWord", "7");
        _sys.Reg[K + "B"] = new("DWord", "9");
        Engine(Def("a", "A")).Apply("a");
        var e = Engine(Def("a", "A", "B"));
        Assert.Empty(e.FindReverted());
        Assert.True(e.NeedsUpdate("a"));
        e.Reapply("a");
        Assert.Equal("9", _sys.Reg[K + "B"].Data);      // reapply never writes a value whose original is not recorded
        e.Update("a");
        Assert.Equal("1", _sys.Reg[K + "B"].Data);
        Assert.False(e.NeedsUpdate("a"));
        Assert.Throws<TweakException>(() => e.Update("a"));
        Engine(Def("a", "A", "B")).Restore("a");
        Assert.Equal("7", _sys.Reg[K + "A"].Data);
        Assert.Equal("9", _sys.Reg[K + "B"].Data);
    }

    [Fact]
    public void A_setting_removed_from_a_tweak_is_still_restored()
    {
        _sys.Reg[K + "B"] = new("String", "mine");
        Engine(Def("a", "A", "B")).Apply("a");
        var e = Engine(Def("a", "A"));
        Assert.Empty(e.FindReverted());
        e.Restore("a");
        Assert.Equal(new RegValue("String", "mine"), _sys.Reg[K + "B"]);
        Assert.False(_sys.Reg.ContainsKey(K + "A"));
    }

    [Fact]
    public void A_failed_update_keeps_what_was_applied()
    {
        Engine(Def("a", "A")).Apply("a");
        _sys.FailWrites.Add(K + "C");
        var e = Engine(Def("a", "A", "B", "C"));
        Assert.Throws<TweakException>(() => e.Update("a"));
        Assert.True(e.IsApplied("a"));
        Assert.Equal("1", _sys.Reg[K + "A"].Data);
        Assert.False(_sys.Reg.ContainsKey(K + "B"));
        Assert.Null(e.PendingJournal);
    }

    [Fact]
    public void An_update_refuses_a_setting_another_applied_tweak_owns()
    {
        Engine(Def("a", "A"), Def("b", "B")).Apply("a");
        Engine(Def("a", "A"), Def("b", "B")).Apply("b");
        Assert.Throws<TweakException>(() => Engine(Def("a", "A", "B"), Def("b", "B")).Update("a"));
    }

    [Theory, InlineData(false), InlineData(true)]
    public void Power_loss_during_an_update_undoes_only_the_new_settings(bool alreadySaved)
    {
        Engine(Def("a", "A")).Apply("a");
        var store = new StateStore(_dir);
        OriginalValue added = new() { Target = K + "B", Existed = true, Kind = "DWord", Data = "9" };
        store.WriteJournal(new PendingJournal { Operation = "update", Subject = "a", Originals = [added] });
        _sys.Reg[K + "B"] = new("DWord", "1");
        if (alreadySaved)
        {
            var applied = store.LoadApplied();
            applied["a"] = new AppliedTweak { Id = "a", Originals = [.. applied["a"].Originals, added] };
            store.SaveApplied(applied);
        }
        var e = Engine(Def("a", "A", "B"));
        e.RecoverJournal();
        Assert.True(e.IsApplied("a"));
        Assert.True(e.NeedsUpdate("a"));
        Assert.Equal("9", _sys.Reg[K + "B"].Data);
        Assert.Equal("1", _sys.Reg[K + "A"].Data);
        e.Restore("a");
        Assert.False(_sys.Reg.ContainsKey(K + "A"));
    }

    [Theory, InlineData("win.web-search.off", "ConnectedSearchUseWeb"), InlineData("win.background-apps.off", "LetAppsRunInBackground")]
    public void People_who_applied_the_old_version_get_the_missing_part(string id, string added)
    {
        var all = TweakRepository.LoadBuiltIn();
        var t = all.First(x => x.Id == id);
        var old = t.Actions.Where(a => a.Name != added).ToList();
        Assert.Equal(t.Actions.Count - 1, old.Count);
        foreach (var a in old) _sys.Reg[a.Target] = new("DWord", a.Value!.Value.ToString());
        new StateStore(_dir).SaveApplied(new() { [id] = new AppliedTweak { Id = id, Originals = old.Select(a => new OriginalValue { Target = a.Target }).ToList() } });
        var e = Engine([.. all]);
        Assert.Empty(e.FindReverted());
        e.Update(id);
        Assert.True(e.IsInTargetState(id));
        e.Restore(id);
        Assert.Empty(_sys.Reg);
    }

    [Fact]
    public void Profile_round_trip_applies_the_same_tweaks_on_another_pc()
    {
        TweakDefinition[] db = [Def("a", "A"), Def("b", "B"), Def("c", "C")];
        var one = Engine(db);
        one.Apply("a"); one.Apply("c");
        var file = Path.Combine(_dir, "p.json");
        ProfileService.Save(ProfileService.Create(one, db, "x"), file);
        one.RestoreAll();
        _sys.Reg[K + "C"] = new("DWord", "1");
        var two = Engine(db);
        var p = ProfileService.Preview(ProfileService.Load(file), two, db);
        Assert.Equal(["a"], p.ToApply.Select(t => t.Id));
        Assert.Equal(["c"], p.AlreadyDone.Select(t => t.Id));
        Assert.DoesNotContain(Environment.UserName, File.ReadAllText(file));
    }

    [Fact]
    public void Profile_cannot_bring_unknown_retired_or_unsuitable_tweaks()
    {
        var all = TweakRepository.LoadBuiltIn();
        var file = Path.Combine(_dir, "p.json");
        Directory.CreateDirectory(_dir);
        File.WriteAllText(file, """{"format":1,"tweaks":["security.defender.off","svc:WinDefend:Disabled","evil","win.news-interests.off","privacy.location.off","PRIVACY.LOCATION.OFF"," "]}""");
        var p = ProfileService.Preview(ProfileService.Load(file), Engine([.. all]), all);
        Assert.Equal(["privacy.location.off"], p.ToApply.Select(t => t.Id));
        Assert.Equal(["win.news-interests.off"], p.NotForThisPc.Select(x => x.Tweak.Id)); // Windows 10 only
        Assert.Equal(3, p.Unknown.Count);
    }

    [Theory, InlineData(""), InlineData("[]"), InlineData("null"), InlineData("{}"), InlineData("not json"), InlineData("""{"format":99,"tweaks":[]}"""), InlineData("""{"format":1,"tweaks":null}""")]
    public void Files_that_are_not_profiles_are_refused(string text)
    {
        Directory.CreateDirectory(_dir);
        var file = Path.Combine(_dir, "p.json");
        File.WriteAllText(file, text);
        Assert.Throws<InvalidDataException>(() => ProfileService.Load(file));
    }

    [Fact]
    public void App_list_has_no_repeats_and_never_matches_system_apps()
    {
        Assert.Equal(AppRemover.Known.Length, AppRemover.Known.Select(k => k.Package.ToLowerInvariant()).Distinct().Count());
        foreach (var keep in new[] { "Microsoft.WindowsStore", "Microsoft.DesktopAppInstaller", "Microsoft.XboxIdentityProvider", "Microsoft.GamingServices", "Microsoft.SecHealthUI", "Microsoft.VCLibs.140.00", "Microsoft.CopilotX", "Microsoft.Windows.ShellExperienceHost", "NVIDIACorp.NVIDIAControlPanel" })
            Assert.Null(AppRemover.Match(keep));
        Assert.NotNull(AppRemover.Match("microsoft.copilot"));
    }

    [Fact]
    public async Task Removed_apps_are_remembered_until_installed_again_and_the_list_on_disk_is_not_trusted()
    {
        var store = new StateStore(_dir);
        AppRemover.SaveRemoved(store, [new() { Name = "Copilot", FamilyName = "Microsoft.Copilot_8wekyb3d8bbwe" }, new() { Name = "x", FamilyName = "Evil.App_1" }]);
        Assert.Equal("Copilot", Assert.Single(AppRemover.Missing(store, [])).Name);
        Assert.Empty(AppRemover.Missing(store, [new(AppRemover.Known[0], "f", "Microsoft.Copilot_8wekyb3d8bbwe")]));
        Assert.False(await AppRemover.TryReinstall(new() { Name = "x", FamilyName = "Evil.App_1" }, store));
        await Assert.ThrowsAsync<TweakException>(() => AppRemover.Remove(new(AppRemover.Known[0], "Microsoft.WindowsStore_1_x64__8wekyb3d8bbwe", "f"), store));
        File.WriteAllText(Path.Combine(_dir, "removed-apps.json"), "\0\0");
        Assert.Empty(AppRemover.Missing(store, []));
    }

    [Theory]
    [InlineData(new ushort[] { 3 }, 1, false), InlineData(new ushort[] { 3 }, 0, false), InlineData(new ushort[] { 10 }, 0, true), InlineData(new ushort[] { 9 }, 2, true)]
    [InlineData(new ushort[] { 31 }, 0, true), InlineData(new ushort[] { }, 2, true), InlineData(new ushort[] { }, 0, false), InlineData(new ushort[] { 13 }, 1, false)]
    public void Laptops_are_told_apart_from_desktops(ushort[] chassis, int type, bool laptop) => Assert.Equal(laptop, HardwareDetector.IsLaptopType(chassis, type));

    [Fact]
    public void Settings_of_another_signed_in_user_go_to_that_user()
    {
        Assert.Equal(@"HKU\S-1-5-21-1\Software\X", SignedInUser.Redirect(@"HKCU\Software\X", "S-1-5-21-1"));
        Assert.Equal(@"HKLM\SOFTWARE\X", SignedInUser.Redirect(@"HKLM\SOFTWARE\X", "S-1-5-21-1"));
        Assert.Equal(@"HKCU\Software\X", SignedInUser.Redirect(@"HKCU\Software\X", null));
        Assert.Null(SignedInUser.Sid);       // the tests run as the signed-in user
        Assert.EndsWith(@"OUROBOROS\users\S-1-5-21-1", StateStore.RootFor("S-1-5-21-1"));
        // The redirected path reaches the same registry Windows shows that user as HKCU.
        var sid = System.Security.Principal.WindowsIdentity.GetCurrent().User!.Value;
        const string key = @"HKCU\Software\OuroborosTest";
        try
        {
            LiveSystemAccess.Instance.WriteValue(SignedInUser.Redirect(key, sid), "x", "DWord", "5");
            Assert.Equal("5", LiveSystemAccess.Instance.ReadValue(key, "x")!.Data);
        }
        finally { Registry.CurrentUser.DeleteSubKeyTree(@"Software\OuroborosTest", false); }
    }

    [Fact]
    public void Typing_services_are_kept_on_but_an_old_change_can_be_restored()
    {
        foreach (var s in new[] { "TabletInputService", "TextInputManagementService" })
        {
            Assert.True(ServiceManager.Knowledge(s).KeepOn);
            Assert.NotNull(ServiceManager.FromId($"svc:{s}:Disabled"));
        }
    }

    [Fact]
    public void Sources_are_secure_links_and_new_tweaks_are_optional()
    {
        var all = TweakRepository.LoadBuiltIn();
        Assert.All(all.SelectMany(t => t.References), r => Assert.StartsWith("https://", r));
        foreach (var id in new[] { "privacy.location.off", "win.edge-ai.off", "win.background-apps.off", "win.long-paths.on" }) Assert.True(all.First(t => t.Id == id).Optional, id);
        Assert.True(all.First(t => t.Id == "cpu.priority-separation.short-fixed").Retired);
    }

    /// <summary>A star means "good for almost everyone". Options that spend power, fix a rare problem or take a function away do not get one.</summary>
    [Fact]
    public void Options_that_cost_something_are_never_recommended()
    {
        var all = TweakRepository.LoadBuiltIn();
        Assert.All(all.Where(t => t.UsesMoreBattery && t.AntiCheatNote is null), t => Assert.True(t.Optional, t.Id));
        Assert.All(all.Where(t => t.Summary.StartsWith("Only ") || t.Description.Contains("Only apply it if")), t => Assert.True(t.Optional, t.Id));
        foreach (var id in new[] { "cpu.sysmain.disabled", "win.fast-startup.off", "gaming.game-dvr.off", "privacy.cross-device.off", "privacy.online-speech.off", "win.toasts.off", "win.widgets.off", "nvidia.vsync.force-off" })
            Assert.True(all.First(t => t.Id == id).Optional, id);
    }

    [Theory]
    [InlineData("Core", false), InlineData("Professional", false), InlineData("ProfessionalEducation", false), InlineData("Enterprise", true), InlineData("IoTEnterpriseS", true), InlineData("Education", true)]
    public void A_policy_that_home_and_pro_ignore_is_not_offered_there(string edition, bool offered)
    {
        var dir = Path.Combine(Path.GetTempPath(), "ouro-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var e = new TweakEngine(TweakRepository.LoadBuiltIn(), new FakeSystem(), new StateStore(dir), new SystemContext("Intel", ["NVIDIA"], 26200, true, edition));
            Assert.Equal(offered, TweakEngine.IsApplicable(e.Evaluate("win.consumer-features.off").State));
        }
        finally { try { Directory.Delete(dir, true); } catch { } }
    }
}
