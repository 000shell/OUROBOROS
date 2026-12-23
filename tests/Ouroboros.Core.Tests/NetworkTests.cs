using System.Text.Json;
using Ouroboros.Core.Engine;
using Ouroboros.Core.Hardware;
using Ouroboros.Core.Network;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.Core.Tests;

public sealed class NetworkTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ouro-net-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    private static PingStats Steady(double ms, int count = 60, int lost = 0, int swing = 0) =>
        PingStats.From(Enumerable.Range(0, count).Select(i => i < lost ? (double?)null : ms + (i % 2) * swing).ToList());

    [Fact]
    public void Stats_count_loss_median_and_jitter()
    {
        var s = PingStats.From([10, 12, null, 10, 12]);
        Assert.Equal((5, 4, 1), (s.Sent, s.Received, s.Lost));
        Assert.Equal(11, s.Median);
        Assert.Equal(2, s.Jitter);
        Assert.Equal(20, s.LossPercent);
        Assert.Equal(0, PingStats.From([null, null]).Received);
    }

    [Fact]
    public void Comparison_ignores_changes_inside_normal_variation()
    {
        Assert.Equal(Verdict.NoClearDifference, PingComparison.Latency(Steady(20), Steady(21)));
        Assert.Equal(Verdict.Better, PingComparison.Latency(Steady(30), Steady(20)));
        Assert.Equal(Verdict.Worse, PingComparison.Latency(Steady(20), Steady(30)));
        // A test that wandered between 20 and 40 ms by itself cannot prove a 10 ms gain.
        var wandering = PingStats.From(Enumerable.Range(0, 60).Select(i => (double?)(i < 30 ? 20 : 40)).ToList());
        Assert.Equal(Verdict.NoClearDifference, PingComparison.Latency(wandering, Steady(20)));
        Assert.Equal(Verdict.NoClearDifference, PingComparison.Loss(Steady(20, lost: 1), Steady(20)));
        Assert.Equal(Verdict.Better, PingComparison.Loss(Steady(20, lost: 12), Steady(20)));
        Assert.Equal(Verdict.NoClearDifference, PingComparison.Latency(Steady(20), PingStats.From([null])));
    }

    private static List<FindingKind> Kinds(DiagnosisInput i) => NetworkDiagnosis.Run(i).Select(f => f.Kind).ToList();
    private static DiagnosisInput Healthy => new(false, 1000, 1000, Steady(1), Steady(10), Steady(17), 1500, false, 1);

    [Fact]
    public void Diagnosis_names_the_first_place_that_fails()
    {
        Assert.Equal([FindingKind.AllGood], Kinds(Healthy));
        Assert.Equal([FindingKind.LinkBelowCapacity], Kinds(Healthy with { LinkMbps = 100 }));
        // Loss at home also shows on everything behind it: only home is blamed.
        Assert.Equal([FindingKind.RouterLoss], Kinds(Healthy with { Router = Steady(1, lost: 6), Internet = Steady(10, lost: 6), Game = Steady(17, lost: 6) }));
        Assert.Equal([FindingKind.InternetLoss], Kinds(Healthy with { Internet = Steady(10, lost: 6), Game = Steady(17, lost: 6) }));
        Assert.Equal([FindingKind.RouteLoss], Kinds(Healthy with { Game = Steady(17, lost: 6) }));
        Assert.Equal([FindingKind.RouteUnstable], Kinds(Healthy with { Game = Steady(17, swing: 20) }));
        Assert.Equal([FindingKind.FarServer], Kinds(Healthy with { Game = Steady(140) }));
        Assert.Equal([FindingKind.SmallPackets], Kinds(Healthy with { PathMtu = 1300 }));
        Assert.Equal([FindingKind.NoReply], Kinds(Healthy with { Internet = Steady(1, lost: 60), Game = null }));
    }

    [Fact]
    public void Diagnosis_does_not_blame_a_router_that_ignores_ping_or_one_lost_packet()
    {
        Assert.Equal([FindingKind.AllGood], Kinds(Healthy with { Router = Steady(1, lost: 60) }));
        Assert.Equal([FindingKind.AllGood], Kinds(Healthy with { Internet = Steady(10, lost: 1) }));
        // One spike of 200 ms in an otherwise steady test.
        Assert.Equal([FindingKind.AllGood], Kinds(Healthy with { Router = PingStats.From(Enumerable.Range(0, 60).Select(i => (double?)(i == 2 ? 200 : 0)).ToList()) }));
        Assert.Equal([FindingKind.AllGood, FindingKind.OnWifi], Kinds(Healthy with { Wifi = true, LinkMbps = 300 }));
        Assert.Equal([FindingKind.AllGood, FindingKind.OldGenericDriver], Kinds(Healthy with { MicrosoftDriver = true, DriverAgeYears = 9 }));
    }

    private static IEnumerable<LoadSample> Moments(int n, double? ping, double down, double up) => Enumerable.Repeat(new LoadSample(ping, down, up), n);

    [Fact]
    public void Load_test_grades_the_rise_and_refuses_to_guess()
    {
        var bad = LoadResult.From([.. Moments(80, 10, 0.1, 0.1), .. Moments(100, 150, 90, 2), .. Moments(100, 60, 1, 40)])!;
        Assert.Equal((10d, 150d, 60d, LoadGrade.Bad), (bad.IdlePing, bad.DownPing, bad.UpPing, bad.Grade));
        var good = LoadResult.From([.. Moments(80, 10, 0.1, 0.1), .. Moments(100, 14, 90, 2)])!;
        Assert.Equal(LoadGrade.Good, good.Grade);
        Assert.Null(good.UpPing); // acknowledgements of a download are not an upload test
        // Low ping but one in ten packets dropped: not a healthy result.
        var drops = LoadResult.From([.. Moments(80, 20, 0.1, 0.1), .. Moments(90, 27, 100, 2), .. Moments(10, null, 100, 2)])!;
        Assert.Equal((LoadGrade.Bad, true), (drops.Grade, drops.LossIsTheProblem));
        // Loss that was already there with a quiet connection is not caused by the load.
        var always = LoadResult.From([.. Moments(72, 20, 0.1, 0.1), .. Moments(8, null, 0.1, 0.1), .. Moments(90, 22, 100, 2), .. Moments(10, null, 100, 2)])!;
        Assert.Equal(LoadGrade.Good, always.Grade);
        Assert.Null(LoadResult.From([.. Moments(200, 10, 0.2, 0.1)]));  // never busy
        Assert.Null(LoadResult.From([.. Moments(200, 90, 80, 2)]));     // never quiet
        Assert.Null(LoadResult.From([]));
    }

    [Fact]
    public void Dns_query_and_answer_are_checked()
    {
        var q = NetworkProbe.BuildQuery(0x1234, "steampowered.com");
        Assert.Equal([0x12, 0x34, 1, 0, 0, 1], q[..6]);
        Assert.Equal(12 + 1 + 12 + 1 + 3 + 1 + 4, q.Length);
        byte[] ok = [0x12, 0x34, 0x81, 0x80, 0, 1, 0, 2, 0, 0, 0, 0];
        Assert.True(NetworkProbe.IsAnswer(ok, 0x1234));
        Assert.False(NetworkProbe.IsAnswer(ok, 0x9999));
        Assert.False(NetworkProbe.IsAnswer([0x12, 0x34, 0x81, 0x83, 0, 1, 0, 0, 0, 0, 0, 0], 0x1234)); // name not found
        Assert.False(NetworkProbe.IsAnswer([1, 2], 0x0102));
    }

    [Fact]
    public void Dns_is_recommended_only_when_clearly_faster_and_reliable()
    {
        var mine = new DnsResult("mine", "x", 30, 32, 32);
        Assert.Null(NetworkProbe.ClearlyFaster(mine, [new("a", "x", 23, 32, 32)])); // 7 ms: nobody notices
        Assert.Equal("a", NetworkProbe.ClearlyFaster(mine, [new("a", "x", 12, 32, 32)])!.Name);
        Assert.Null(NetworkProbe.ClearlyFaster(mine, [new("a", "x", 5, 20, 32)]));
        Assert.Null(NetworkProbe.ClearlyFaster(mine, [new("a", "x", null, 0, 6)]));
    }

    [Fact]
    public void Valve_list_route_and_link_speeds_are_read()
    {
        var r = NetworkProbe.ParseRegions("""{"pops":{"gru":{"desc":"Sao Paulo (Brazil)","relays":[{"ipv4":"155.133.227.35"}]},"xxx":{"desc":"no relays"},"bad":{"relays":[{"ipv4":"nope"}]}}}""");
        Assert.Equal(["gru"], r.Select(x => x.Code));
        RouteHop H(int n, string? a) => new(n, a, a is null ? null : 1, 3, 3);
        Assert.Equal(3, NetworkProbe.TrimRoute([H(1, "a"), H(2, null), H(3, "t"), H(4, "t")], "t").Count);
        Assert.Single(NetworkProbe.TrimRoute([H(1, "a"), H(2, null)], "t"));
        Assert.Empty(NetworkProbe.TrimRoute([H(1, null)], "t"));
        Assert.Equal(1000, ActiveAdapter.MaxSpeed(["0", "1", "2", "3", "4", "6"]));
        Assert.Null(ActiveAdapter.MaxSpeed(["0"]));
    }

    private const string Adapter = "{11111111-2222-3333-4444-555555555555}";

    [Fact]
    public void Dns_change_restores_the_users_own_servers_or_automatic()
    {
        var sys = new FakeSystem();
        var e = new TweakEngine([], sys, new StateStore(_dir), new("Intel", [], 26100, true)) { Resolver = GeneratedTweaks.FromId };
        string cf = GeneratedTweaks.DnsId(Adapter, "Cloudflare", false), gg = GeneratedTweaks.DnsId(Adapter, "Google", true), key = "Dns:" + Adapter;
        e.Apply(cf);
        Assert.Equal("1.1.1.1,1.0.0.1|", sys.Ext[key]);
        Assert.Throws<TweakException>(() => e.Apply(gg)); // two DNS choices on one adapter: undo the first one
        e.Restore(cf);
        Assert.False(sys.Ext.ContainsKey(key));
        sys.Ext[key] = "192.168.0.10|";
        e.Apply(gg);
        Assert.Contains("2001:4860", sys.Ext[key]);
        e.Restore(gg);
        Assert.Equal("192.168.0.10|", sys.Ext[key]);
    }

    [Fact]
    public void Dns_and_repair_ids_from_disk_are_validated()
    {
        static string B(string s) => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(s)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        Assert.Null(GeneratedTweaks.FromId("dns:" + B(@"..\x|Cloudflare|4")));
        Assert.Null(GeneratedTweaks.FromId("dns:" + B(Adapter + "|Someone|4")));
        Assert.Null(GeneratedTweaks.FromId("nicfix:" + B(@"..\0|*RSS")));
        Assert.Null(GeneratedTweaks.FromId("nicfix:" + B("0001|NetworkAddress")));
        Assert.Null(GeneratedTweaks.FromId("tcp:" + B("other")));
        Assert.Null(GeneratedTweaks.FromId("clock:" + B("testsigning")));
        Assert.Equal("useplatformclock", GeneratedTweaks.FromId(GeneratedTweaks.PlatformClockId)!.Actions[0].Key);
        Assert.Equal(ActionType.Tcp, GeneratedTweaks.FromId(GeneratedTweaks.AutoTuningId)!.Actions[0].Type);
        Assert.All(GeneratedTweaks.DnsProviders, p => Assert.True(GeneratedTweaks.FromId(GeneratedTweaks.DnsId(Adapter, p.Name, true))!.Optional));
    }

    [Fact]
    public void Backup_survives_a_round_trip_and_rejects_other_files()
    {
        Directory.CreateDirectory(_dir);
        var f = Path.Combine(_dir, "b.json");
        var now = NetworkBackup.Capture(); // read-only
        now.Save(f);
        var back = NetworkBackup.Load(f);
        Assert.Equal(JsonSerializer.Serialize(now), JsonSerializer.Serialize(back));
        Assert.Empty(back.Differences()); // nothing changed since: nothing to restore
        File.WriteAllText(f, "not json");
        Assert.Throws<InvalidDataException>(() => NetworkBackup.Load(f));
    }
}
