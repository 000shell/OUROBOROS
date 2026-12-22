using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;

namespace Ouroboros.Core.Network;

public sealed record GameRegion(string Code, string Name, string Address, double? Ping);
public sealed record RouteHop(int Number, string? Address, double? Ping, int Answered, int Sent);
public sealed record DnsResult(string Name, string Server, double? Median, int Answered, int Sent);

/// <summary>Read-only measurements. Nothing here changes Windows, and nothing runs unless the user starts it.</summary>
public static class NetworkProbe
{
    public const string InternetTarget = "1.1.1.1";
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };

    private static async Task<double?> PingOnce(IPAddress target, int timeout, int ttl = 128, byte[]? payload = null, bool dontFragment = false)
    {
        try
        {
            using var ping = new Ping();
            var r = await ping.SendPingAsync(target, timeout, payload ?? new byte[32], new PingOptions(ttl, dontFragment)).ConfigureAwait(false);
            return r.Status == IPStatus.Success ? r.RoundtripTime : null;
        }
        catch (Exception e) when (e is PingException or SocketException) { return null; }
    }

    /// <summary>Sends pings at a steady pace, without waiting for slow ones, so lost packets do not stretch the test.</summary>
    public static async Task<PingStats> PingSeries(string address, int count, int intervalMs, CancellationToken ct)
    {
        var target = IPAddress.Parse(address);
        // The first pings also pay for starting up (address lookup on the local network, code loading): not counted.
        for (int i = 0; i < 3; i++) await PingOnce(target, 500).ConfigureAwait(false);
        var tasks = new List<Task<double?>>(count);
        for (int i = 0; i < count; i++)
        {
            tasks.Add(PingOnce(target, 1500));
            await Task.Delay(intervalMs, ct).ConfigureAwait(false);
        }
        return PingStats.From(await Task.WhenAll(tasks).ConfigureAwait(false));
    }

    // ---------- game servers ----------

    private static List<GameRegion>? _regions;

    /// <summary>Counter-Strike 2 relays by region, from Valve's public list.</summary>
    public static List<GameRegion> ParseRegions(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var list = new List<GameRegion>();
        foreach (var pop in doc.RootElement.GetProperty("pops").EnumerateObject())
        {
            if (!pop.Value.TryGetProperty("relays", out var relays) || relays.GetArrayLength() == 0) continue;
            var ip = relays[0].TryGetProperty("ipv4", out var v) ? v.GetString() : null;
            if (!IPAddress.TryParse(ip, out _)) continue;
            list.Add(new(pop.Name, pop.Value.TryGetProperty("desc", out var d) ? d.GetString() ?? pop.Name : pop.Name, ip, null));
        }
        return list;
    }

    /// <summary>Regions that answer, nearest first. Empty when Valve's list cannot be reached.</summary>
    public static async Task<List<GameRegion>> GameRegions(CancellationToken ct)
    {
        try { _regions ??= ParseRegions(await Http.GetStringAsync("https://api.steampowered.com/ISteamApps/GetSDRConfig/v1/?appid=730", ct).ConfigureAwait(false)); }
        catch (Exception e) when (e is HttpRequestException or JsonException or KeyNotFoundException or InvalidOperationException || (e is TaskCanceledException && !ct.IsCancellationRequested)) { return []; }
        var measured = await Task.WhenAll(_regions.Select(async r =>
        {
            double? best = null;
            for (int i = 0; i < 3; i++) if (await PingOnce(IPAddress.Parse(r.Address), 1000).ConfigureAwait(false) is { } ms) best = best is null ? ms : Math.Min(best.Value, ms);
            return r with { Ping = best };
        })).ConfigureAwait(false);
        ct.ThrowIfCancellationRequested();
        return measured.Where(r => r.Ping is not null).OrderBy(r => r.Ping).ToList();
    }

    // ---------- packet size and route ----------

    /// <summary>Largest packet that reaches the internet in one piece (path MTU), or null when the test gets no answer.</summary>
    public static async Task<int?> PathMtu(CancellationToken ct)
    {
        var target = IPAddress.Parse(InternetTarget);
        async Task<bool> Fits(int mtu)
        {
            ct.ThrowIfCancellationRequested();
            for (int i = 0; i < 2; i++) if (await PingOnce(target, 1000, payload: new byte[mtu - 28], dontFragment: true).ConfigureAwait(false) is not null) return true;
            return false;
        }
        if (await Fits(1500).ConfigureAwait(false)) return 1500;
        int low = 1200, high = 1500;
        if (!await Fits(low).ConfigureAwait(false)) return null;
        while (high - low > 1)
        {
            var mid = (low + high) / 2;
            if (await Fits(mid).ConfigureAwait(false)) low = mid; else high = mid;
        }
        return low;
    }

    public static async Task<List<RouteHop>> Route(string address, CancellationToken ct)
    {
        const int probes = 3, maxHops = 30;
        var target = IPAddress.Parse(address);
        var hops = await Task.WhenAll(Enumerable.Range(1, maxHops).Select(async ttl =>
        {
            string? from = null; var times = new List<double>();
            for (int i = 0; i < probes && !ct.IsCancellationRequested; i++)
            {
                try
                {
                    using var ping = new Ping();
                    var sw = Stopwatch.StartNew(); // Windows reports no time for "TTL expired" replies
                    var r = await ping.SendPingAsync(target, 1200, new byte[32], new PingOptions(ttl, true)).ConfigureAwait(false);
                    if (r.Status is not (IPStatus.Success or IPStatus.TtlExpired)) continue;
                    from ??= r.Address.ToString();
                    times.Add(r.Status == IPStatus.Success ? r.RoundtripTime : sw.Elapsed.TotalMilliseconds);
                }
                catch (Exception e) when (e is PingException or SocketException) { }
            }
            return new RouteHop(ttl, from, times.Count == 0 ? null : times.Min(), times.Count, probes);
        })).ConfigureAwait(false);
        ct.ThrowIfCancellationRequested();
        return TrimRoute(hops, address);
    }

    /// <summary>Cuts the list at the destination, or after the last router that answered.</summary>
    public static List<RouteHop> TrimRoute(IReadOnlyList<RouteHop> hops, string target)
    {
        var end = hops.ToList().FindIndex(h => h.Address == target);
        if (end < 0) end = hops.ToList().FindLastIndex(h => h.Address is not null);
        return hops.Take(end + 1).ToList();
    }

    // ---------- DNS ----------

    private static readonly string[] DnsNames = ["google.com", "youtube.com", "steampowered.com", "discord.com", "twitch.tv", "microsoft.com", "cloudflare.com", "wikipedia.org"];

    public static byte[] BuildQuery(ushort id, string name)
    {
        var b = new List<byte> { (byte)(id >> 8), (byte)id, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0 };
        foreach (var label in name.Split('.')) { b.Add((byte)label.Length); b.AddRange(System.Text.Encoding.ASCII.GetBytes(label)); }
        b.AddRange([0, 0, 1, 0, 1]);
        return [.. b];
    }

    /// <summary>A reply to this query, without an error, that has at least one answer.</summary>
    public static bool IsAnswer(byte[] reply, ushort id) =>
        reply.Length >= 12 && reply[0] == (byte)(id >> 8) && reply[1] == (byte)id && (reply[2] & 0x80) != 0 && (reply[3] & 0x0F) == 0 && (reply[6] | reply[7]) != 0;

    /// <summary>Asks one DNS server for well-known names, one at a time, straight over UDP so the Windows cache plays no part.</summary>
    public static async Task<DnsResult> TimeDns(string name, string server, CancellationToken ct)
    {
        const int rounds = 4;
        var times = new List<double>(); var sent = 0;
        var end = new IPEndPoint(IPAddress.Parse(server), 53);
        for (int round = 0; round < rounds; round++)
            foreach (var host in DnsNames)
            {
                ct.ThrowIfCancellationRequested();
                if (sent >= 6 && times.Count == 0) return new(name, server, null, 0, sent); // this server does not answer
                sent++;
                var id = (ushort)Random.Shared.Next(1, 65536);
                try
                {
                    using var udp = new UdpClient(end.AddressFamily);
                    udp.Connect(end);
                    using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    limit.CancelAfter(1000);
                    var sw = Stopwatch.StartNew();
                    await udp.SendAsync(BuildQuery(id, host), limit.Token).ConfigureAwait(false);
                    var r = await udp.ReceiveAsync(limit.Token).ConfigureAwait(false);
                    if (IsAnswer(r.Buffer, id)) times.Add(sw.Elapsed.TotalMilliseconds);
                }
                catch (Exception e) when (e is SocketException || (e is OperationCanceledException && !ct.IsCancellationRequested)) { }
            }
        return new(name, server, times.Count == 0 ? null : PingStats.MedianOf(times), times.Count, sent);
    }

    /// <summary>The fastest reliable server, only when it beats the current one by enough to matter.</summary>
    public static DnsResult? ClearlyFaster(DnsResult? current, IEnumerable<DnsResult> others)
    {
        var best = others.Where(o => o.Median is not null && o.Answered >= o.Sent * 0.95).MinBy(o => o.Median);
        if (best is null) return null;
        if (current?.Median is not { } now) return best;
        return now - best.Median > Math.Max(10, now * 0.3) ? best : null;
    }

    // ---------- connection in use ----------

    /// <summary>Pings while the user runs a download or a speed test, reading how busy the adapter is at each moment.</summary>
    public static async Task<List<LoadSample>> WatchLoad(string adapterId, string address, TimeSpan duration, IProgress<LoadSample>? progress, CancellationToken ct)
    {
        var nic = NetworkInterface.GetAllNetworkInterfaces().First(n => n.Id == adapterId);
        var target = IPAddress.Parse(address);
        var pending = new List<(Task<double?> Ping, double Down, double Up)>();
        var clock = Stopwatch.StartNew();
        var history = new Queue<(double At, long In, long Out)>();
        while (clock.Elapsed < duration)
        {
            var s = nic.GetIPStatistics(); var at = clock.Elapsed.TotalSeconds;
            history.Enqueue((at, s.BytesReceived, s.BytesSent));
            while (history.Count > 6) history.Dequeue();
            var first = history.Peek(); var span = at - first.At;
            double down = span > 0 ? (s.BytesReceived - first.In) * 8 / span / 1e6 : 0, up = span > 0 ? (s.BytesSent - first.Out) * 8 / span / 1e6 : 0;
            pending.Add((PingOnce(target, 2000), Math.Max(0, down), Math.Max(0, up)));
            if (pending.Count % 5 == 0)
                progress?.Report(new(pending.LastOrDefault(p => p.Ping.IsCompletedSuccessfully).Ping?.Result, down, up));
            await Task.Delay(100, ct).ConfigureAwait(false);
        }
        await Task.WhenAll(pending.Select(p => p.Ping)).ConfigureAwait(false);
        return pending.Select(p => new LoadSample(p.Ping.Result, p.Down, p.Up)).ToList();
    }
}
