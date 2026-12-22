namespace Ouroboros.Core.Network;

public enum FindingKind
{
    AllGood, NoReply, LinkBelowCapacity, RouterLoss, RouterSlow, InternetLoss, InternetUnstable, RouteLoss, RouteUnstable, FarServer, OnWifi, SmallPackets, OldGenericDriver
}

public enum Severity { Good, Info, Warning, Problem }

public sealed record Finding(FindingKind Kind, Severity Severity, double A = 0, double B = 0);

/// <summary>What the diagnosis looks at. Null = not measured or not available.</summary>
public sealed record DiagnosisInput(bool Wifi, double LinkMbps, double? MaxMbps, PingStats? Router, PingStats? Internet, PingStats? Game, int? PathMtu, bool MicrosoftDriver, int? DriverAgeYears);

/// <summary>Turns measurements into conclusions, following the path outwards: cable, router, provider, route to the game.</summary>
public static class NetworkDiagnosis
{
    private const int LossLimit = 3;       // packets; one or two lost pings happen on healthy connections
    private const double JitterLimit = 8;  // ms

    public static List<Finding> Run(DiagnosisInput i)
    {
        var list = new List<Finding>();
        if (i.Internet is not { Received: > 0 } && i.Game is not { Received: > 0 })
        {
            list.Add(new(FindingKind.NoReply, Severity.Problem));
            return list;
        }
        if (!i.Wifi && i.MaxMbps is { } max && i.LinkMbps > 0 && i.LinkMbps < max * 0.9)
            list.Add(new(FindingKind.LinkBelowCapacity, Severity.Warning, i.LinkMbps, max));

        // A router that answers no ping at all only has ping turned off; that says nothing about the connection.
        var homeProblem = false;
        if (i.Router is { Received: > 0 } r)
        {
            if (r.Lost >= LossLimit) { homeProblem = true; list.Add(new(FindingKind.RouterLoss, Severity.Problem, r.LossPercent)); }
            else if (r.Median > (i.Wifi ? 10 : 4) || r.SustainedJitter > (i.Wifi ? 6 : 3)) { homeProblem = true; list.Add(new(FindingKind.RouterSlow, Severity.Warning, r.Median, r.SustainedJitter)); }
        }

        // Trouble that already exists at home shows up everywhere behind it: do not blame the provider too.
        if (!homeProblem)
        {
            var internetBad = false;
            if (i.Internet is { Received: > 0 } n)
            {
                if (n.Lost >= LossLimit) { internetBad = true; list.Add(new(FindingKind.InternetLoss, Severity.Problem, n.LossPercent)); }
                else if (n.SustainedJitter > JitterLimit) { internetBad = true; list.Add(new(FindingKind.InternetUnstable, Severity.Warning, n.SustainedJitter)); }
            }
            if (!internetBad && i.Game is { Received: > 0 } g)
            {
                if (g.Lost >= LossLimit) list.Add(new(FindingKind.RouteLoss, Severity.Problem, g.LossPercent));
                else if (g.SustainedJitter > JitterLimit) list.Add(new(FindingKind.RouteUnstable, Severity.Warning, g.SustainedJitter));
            }
        }
        if (i.Game is { Received: > 0, Median: > 80 } far) list.Add(new(FindingKind.FarServer, Severity.Info, far.Median));
        if (i.PathMtu is < 1380) list.Add(new(FindingKind.SmallPackets, Severity.Warning, i.PathMtu.Value));

        if (list.Count == 0) list.Add(new(FindingKind.AllGood, Severity.Good));
        if (i.Wifi) list.Add(new(FindingKind.OnWifi, Severity.Info));
        if (i.MicrosoftDriver && i.DriverAgeYears is >= 5) list.Add(new(FindingKind.OldGenericDriver, Severity.Info, i.DriverAgeYears.Value));
        return list;
    }
}
