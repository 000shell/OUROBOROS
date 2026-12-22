namespace Ouroboros.Core.Network;

/// <summary>
/// Result of a series of pings. Times are whole milliseconds, the resolution Windows reports.
/// Jitter is the average change between consecutive replies.
/// </summary>
public sealed record PingStats(int Sent, int Received, double Median, double Jitter, double Max, double[] BlockMedians, double[] BlockJitters)
{
    public int Lost => Sent - Received;
    public double LossPercent => Sent == 0 ? 0 : 100.0 * Lost / Sent;

    /// <summary>Jitter present during most of the test. One isolated spike raises <see cref="Jitter"/> but not this.</summary>
    public double SustainedJitter => BlockJitters.Length == 0 ? Jitter : MedianOf(BlockJitters);

    private const int Blocks = 5;

    /// <summary>Null samples are pings without a reply.</summary>
    public static PingStats From(IReadOnlyList<double?> samples)
    {
        var ok = samples.OfType<double>().ToList();
        if (ok.Count == 0) return new(samples.Count, 0, 0, 0, 0, [], []);
        var size = Math.Max(1, samples.Count / Blocks);
        var blocks = samples.Chunk(size).Select(b => b.OfType<double>().ToList()).Where(b => b.Count >= 3).ToList();
        return new(samples.Count, ok.Count, MedianOf(ok), JitterOf(ok), ok.Max(), blocks.Select(MedianOf).ToArray(), blocks.Select(JitterOf).ToArray());
    }

    public static double MedianOf(IReadOnlyCollection<double> values)
    {
        if (values.Count == 0) return 0;
        var s = values.Order().ToArray();
        return (s[(s.Length - 1) / 2] + s[s.Length / 2]) / 2;
    }

    private static double JitterOf(IReadOnlyList<double> v) => v.Count < 2 ? 0 : v.Zip(v.Skip(1), (a, b) => Math.Abs(b - a)).Average();
}

public enum Verdict { NoClearDifference, Better, Worse }

/// <summary>Before/after comparison. A change counts only when it is larger than the variation inside the tests themselves.</summary>
public static class PingComparison
{
    public static Verdict Latency(PingStats before, PingStats after) => Judge(before.Median, after.Median, Noise(before.BlockMedians, after.BlockMedians), before, after);
    public static Verdict Jitter(PingStats before, PingStats after) => Judge(before.Jitter, after.Jitter, Noise(before.BlockJitters, after.BlockJitters), before, after);

    public static Verdict Loss(PingStats before, PingStats after)
    {
        if (before.Sent == 0 || after.Sent == 0) return Verdict.NoClearDifference;
        double p1 = (double)before.Lost / before.Sent, p2 = (double)after.Lost / after.Sent, p = (double)(before.Lost + after.Lost) / (before.Sent + after.Sent);
        var error = Math.Sqrt(p * (1 - p) * (1.0 / before.Sent + 1.0 / after.Sent));
        if (error == 0 || Math.Abs(p1 - p2) < 2 * error || Math.Abs(before.Lost - after.Lost) < 3) return Verdict.NoClearDifference;
        return p2 < p1 ? Verdict.Better : Verdict.Worse;
    }

    /// <summary>The widest spread seen inside either test, and never less than the 1 ms resolution of the measurement.</summary>
    private static double Noise(double[] a, double[] b) => Math.Max(1, Math.Max(Spread(a), Spread(b)));
    private static double Spread(double[] v) => v.Length == 0 ? 0 : v.Max() - v.Min();

    private static Verdict Judge(double before, double after, double noise, PingStats b, PingStats a)
    {
        if (b.Received == 0 || a.Received == 0 || Math.Abs(after - before) <= noise) return Verdict.NoClearDifference;
        return after < before ? Verdict.Better : Verdict.Worse;
    }
}

/// <summary>One moment of the test with the connection in use: ping (null = lost) and traffic at that time, in Mbps.</summary>
public sealed record LoadSample(double? Ping, double DownMbps, double UpMbps);

public enum LoadGrade { Good, Fair, Bad, VeryBad }

/// <summary>How much the ping rises, and how many packets are lost, while the connection is busy (bufferbloat).</summary>
public sealed record LoadResult(double IdlePing, double? DownPing, double? UpPing, double PeakDown, double PeakUp, double IdleLossPercent, double BusyLossPercent)
{
    public const double MinimumPeak = 3; // Mbps: below this nothing really used the connection

    public double Increase => Math.Max(0, Math.Max(DownPing ?? 0, UpPing ?? 0) - IdlePing);
    /// <summary>Loss that appears only while the connection is busy.</summary>
    public double AddedLoss => Math.Max(0, BusyLossPercent - IdleLossPercent);
    private LoadGrade PingGrade => Increase < 30 ? LoadGrade.Good : Increase < 60 ? LoadGrade.Fair : Increase < 200 ? LoadGrade.Bad : LoadGrade.VeryBad;
    private LoadGrade LossGrade => AddedLoss < 2 ? LoadGrade.Good : AddedLoss < 5 ? LoadGrade.Fair : LoadGrade.Bad;
    /// <summary>The worse of the two: a router may drop packets instead of making them wait.</summary>
    public LoadGrade Grade => (LoadGrade)Math.Max((int)PingGrade, (int)LossGrade);
    public bool LossIsTheProblem => LossGrade > PingGrade;

    /// <summary>Null when the connection was never busy, or never quiet, during the test: nothing can be concluded then.</summary>
    public static LoadResult? From(IReadOnlyList<LoadSample> samples)
    {
        if (samples.Count == 0) return null;
        double down = samples.Max(s => s.DownMbps), up = samples.Max(s => s.UpMbps);
        bool useDown = down >= MinimumPeak, useUp = up >= MinimumPeak;
        if (!useDown && !useUp) return null;
        var idle = samples.Where(s => s.DownMbps < Math.Max(1, down * 0.1) && s.UpMbps < Math.Max(1, up * 0.1)).ToList();
        // Upload acknowledges a download with a little traffic of its own, so each direction is judged against its own peak.
        bool IsDown(LoadSample s) => useDown && s.DownMbps > down * 0.5;
        bool IsUp(LoadSample s) => useUp && s.UpMbps > up * 0.5 && s.UpMbps > s.DownMbps * 0.5;
        var busyDown = samples.Where(IsDown).ToList();
        var busyUp = samples.Where(IsUp).ToList();
        if (Answered(idle).Count < 10) return null;
        var d = Answered(busyDown).Count >= 10 ? PingStats.MedianOf(Answered(busyDown)) : (double?)null;
        var u = Answered(busyUp).Count >= 10 ? PingStats.MedianOf(Answered(busyUp)) : (double?)null;
        if (d is null && u is null) return null;
        var busy = samples.Where(s => IsDown(s) || IsUp(s)).ToList(); // not Union: it would merge equal moments and distort the loss
        return new(PingStats.MedianOf(Answered(idle)), d, u, down, up, 100.0 * idle.Count(s => s.Ping is null) / idle.Count, 100.0 * busy.Count(s => s.Ping is null) / busy.Count);
    }

    private static List<double> Answered(IEnumerable<LoadSample> s) => s.Select(x => x.Ping).OfType<double>().ToList();
}
