namespace Ouroboros.Core.Detection;

public enum PcFinding { SlowRefresh, OneMemoryStick, SlowCable, FullDisk }

/// <param name="Now">What this PC has: Hz, sticks, Mbps or free GB.</param>
/// <param name="Max">What it could have, when known.</param>
public sealed record PcWarning(PcFinding Kind, double Now, double Max = 0, string Name = "");

/// <summary>Common causes of a slow PC that no Windows setting fixes. It only looks; nothing is changed.</summary>
public static class PcCheck
{
    public static List<PcWarning> Evaluate(IEnumerable<(int NowHz, int MaxHz)> monitors, int memorySticks, (double Mbps, double? MaxMbps)? cable, (string Name, double FreeGb, double TotalGb)? disk)
    {
        var list = new List<PcWarning>();
        // 59 and 60 Hz are the same rate, written in two ways.
        list.AddRange(monitors.Where(m => m.MaxHz > m.NowHz + 1).Select(m => new PcWarning(PcFinding.SlowRefresh, m.NowHz, m.MaxHz)));
        if (memorySticks == 1) list.Add(new(PcFinding.OneMemoryStick, 1));
        if (cable is { Mbps: > 0, MaxMbps: { } max } c && c.Mbps < max * 0.9) list.Add(new(PcFinding.SlowCable, c.Mbps, max));
        // A tenth of a small disk, but never more than 25 GB: a tenth of a large one is not "almost full".
        if (disk is { } d && d.FreeGb < Math.Min(d.TotalGb * 0.1, 25)) list.Add(new(PcFinding.FullDisk, d.FreeGb, d.TotalGb, d.Name));
        return list;
    }
}
