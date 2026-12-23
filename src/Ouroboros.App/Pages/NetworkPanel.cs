using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Ouroboros.App.Infrastructure;
using Ouroboros.Core.Hardware;
using Ouroboros.Core.Network;
using Ouroboros.Core.Platform;

namespace Ouroboros.App.Pages;

/// <summary>
/// Network tools above the network tweaks: find the cause of lag first, then change something, then measure again.
/// Every test runs only when the user starts it. One tool is shown at a time.
/// </summary>
public sealed class NetworkPanel : Border
{
    private readonly StackPanel _area = new() { Margin = new Thickness(0, 14, 0, 0) };
    private readonly WrapPanel _buttons = new() { Margin = new Thickness(0, 14, 0, 0) };
    private CancellationTokenSource? _run;

    /// <summary>One finished diagnosis, as kept for the before/after comparison.</summary>
    public sealed record SavedTest(DateTime At, string AdapterId, string? Router, string? GameServer, PingStats? RouterStats, PingStats? InternetStats, PingStats? GameStats);

    private static string BeforePath => Path.Combine(AppState.Store.Root, "network-before.json");
    private static string BackupDir => Path.Combine(AppState.Store.Root, "network-backups");

    public NetworkPanel()
    {
        Style = Ui.St("Panel");
        Margin = new Thickness(0, 0, 14, 14);
        var head = new DockPanel();
        head.Children.Add(Ui.IconBox("Network", "Accent", 40));
        var t = new StackPanel { Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        t.Children.Add(new TextBlock { Text = L.S("Find out why your connection lags", "Descubra a causa do atraso na conexão"), Style = Ui.St("H2"), Margin = new Thickness(0) });
        t.Children.Add(Ui.Muted(L.S("The tests change nothing in Windows. Close downloads and streams first.", "Os testes não mudam nada no Windows. Feche downloads e transmissões antes.")));
        head.Children.Add(t);
        Tool(L.S("Diagnose connection", "Diagnosticar conexão"), DiagnoseAsync, "Primary");
        Tool(L.S("Test with the connection in use", "Testar com a internet em uso"), LoadAsync);
        Tool(L.S("Compare DNS", "Comparar DNS"), DnsAsync);
        Tool(L.S("See the route", "Ver a rota"), RouteAsync);
        Tool(L.S("Backup and reset", "Backup e reset"), BackupAsync);
        var sp = new StackPanel();
        sp.Children.Add(head);
        sp.Children.Add(_buttons);
        sp.Children.Add(_area);
        Child = sp;
        Unloaded += (_, _) => _run?.Cancel();
    }

    private void Tool(string label, Func<CancellationToken, Task> run, string? style = null)
    {
        var b = Ui.Button(label, () => _ = StartAsync(run), style);
        b.Margin = new Thickness(0, 0, 8, 8);
        _buttons.Children.Add(b);
    }

    private async Task StartAsync(Func<CancellationToken, Task> run)
    {
        _run?.Cancel();
        var mine = _run = new CancellationTokenSource();
        _area.Children.Clear();
        try { await run(mine.Token); }
        catch (OperationCanceledException) { }
        catch (Exception e)
        {
            AppState.Log("network tool failed: " + e);
            if (_run != mine) return;
            _area.Children.Clear();
            Say(L.S("The test could not finish: ", "O teste não conseguiu terminar: ") + e.Message, "Warning");
        }
    }

    // ---------- small builders ----------

    private void Say(string text, string tone = "Muted") => _area.Children.Add(tone == "Muted" ? Ui.Muted(text) : Ui.Alert(text, tone));

    private TextBlock Status(string text)
    {
        var s = Ui.Muted(text);
        _area.Children.Clear();
        _area.Children.Add(s);
        return s;
    }

    private void Heading(string text) => _area.Children.Add(new TextBlock { Text = text, Style = Ui.St("H2"), Margin = new Thickness(0, 14, 0, 8) });

    private static string Ms(double v) => v < 0.05 ? L.S("under 1 ms", "menos de 1 ms") : $"{v.ToString(v < 10 && v % 1 != 0 ? "0.0" : "0", L.Culture)} ms";
    private static string Pct(double v) => $"{v.ToString("0.#", L.Culture)}%";
    internal static string Speed(double mbps) => mbps >= 1000 ? $"{(mbps / 1000).ToString("0.#", L.Culture)} Gbps" : $"{mbps.ToString("0", L.Culture)} Mbps";

    private static Border Card(string value, string caption, string? detail = null, string? tone = null)
    {
        var sp = new StackPanel();
        var v = new TextBlock { Text = value, Style = Ui.St("Stat"), FontSize = 26 };
        if (tone is not null) v.Foreground = Ui.Br(tone);
        sp.Children.Add(v);
        sp.Children.Add(new TextBlock { Text = caption, Style = Ui.St("MutedText"), FontSize = 12.5 });
        if (detail is not null) sp.Children.Add(new TextBlock { Text = detail, Style = Ui.St("MutedText"), FontSize = 12, TextWrapping = TextWrapping.Wrap });
        return new Border { Child = sp, Style = Ui.St("Card"), Width = 216, Margin = new Thickness(0, 0, 10, 10) };
    }

    private static Border StatCard(string name, PingStats? s) => s is not { Received: > 0 }
        ? Card("—", name, L.S("no reply", "sem resposta"))
        : Card(Ms(s.Median), name, L.S($"jitter {Ms(s.Jitter)} · {s.Lost} of {s.Sent} lost", $"jitter {Ms(s.Jitter)} · {s.Lost} de {s.Sent} perdidos"));

    private void Row(string left, string right, bool strong = false)
    {
        var d = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
        var r = new TextBlock { Text = right, FontWeight = FontWeights.SemiBold, Margin = new Thickness(16, 0, 0, 0) };
        DockPanel.SetDock(r, Dock.Right);
        d.Children.Add(r);
        d.Children.Add(new TextBlock { Text = left, TextWrapping = TextWrapping.Wrap, FontWeight = strong ? FontWeights.SemiBold : FontWeights.Normal });
        _area.Children.Add(d);
    }

    private static readonly Dictionary<string, string> PtRegions = new()
    {
        ["gru"] = "São Paulo", ["scl"] = "Santiago (Chile)", ["eze"] = "Buenos Aires", ["lim"] = "Lima (Peru)", ["iad"] = "Virgínia (EUA)", ["atl"] = "Atlanta (EUA)",
        ["mad"] = "Madri", ["fra"] = "Frankfurt", ["par"] = "Paris", ["lhr"] = "Londres", ["ord"] = "Chicago (EUA)", ["dfw"] = "Dallas (EUA)", ["lax"] = "Los Angeles (EUA)",
    };
    private static string RegionName(GameRegion r) => PtRegions.TryGetValue(r.Code, out var n) ? L.S("region:" + r.Code, n) is var t && t.StartsWith("region:") ? r.Name : t : r.Name;

    private static ActiveAdapter? Adapter(NetworkPanel p)
    {
        var a = ActiveAdapter.Find();
        if (a is null) { p._area.Children.Clear(); p.Say(L.S("No active internet connection was found.", "Nenhuma conexão de internet ativa foi encontrada."), "Warning"); }
        return a;
    }

    // ---------- diagnosis and before/after ----------

    private async Task DiagnoseAsync(CancellationToken ct)
    {
        Status(L.S("Looking for the nearest Counter-Strike 2 servers…", "Procurando os servidores mais próximos do Counter-Strike 2…"));
        if (Adapter(this) is not { } a) return;
        var regions = await NetworkProbe.GameRegions(ct);
        var game = regions.FirstOrDefault();
        Status(L.S("Measuring for about 12 seconds…", "Medindo por uns 12 segundos…"));
        const int count = 60, every = 200;
        Task<PingStats?> Series(string? ip) => ip is null ? Task.FromResult<PingStats?>(null) : Wrap(NetworkProbe.PingSeries(ip, count, every, ct));
        static async Task<PingStats?> Wrap(Task<PingStats> t) => await t;
        Task<PingStats?> r = Series(a.Router), n = Series(NetworkProbe.InternetTarget), g = Series(game?.Address);
        await Task.WhenAll(r, n, g);
        var mtu = await NetworkProbe.PathMtu(ct);
        ct.ThrowIfCancellationRequested();
        var test = new SavedTest(DateTime.Now, a.Id, a.Router, game?.Address, r.Result, n.Result, g.Result);
        ShowDiagnosis(a, regions, test, mtu);
    }

    internal void ShowDiagnosis(ActiveAdapter a, List<GameRegion> regions, SavedTest test, int? mtu)
    {
        _area.Children.Clear();
        var findings = NetworkDiagnosis.Run(new(a.Wifi, a.LinkMbps, a.MaxMbps, test.RouterStats, test.InternetStats, test.GameStats, mtu, a.MicrosoftDriver, a.DriverAgeYears));
        foreach (var f in findings)
        {
            var (title, advice) = Explain(f);
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Foreground = Ui.Br(f.Severity switch { Severity.Good => "Success", Severity.Problem => "Danger", Severity.Warning => "Warning", _ => "Text" }) });
            sp.Children.Add(new TextBlock { Text = advice, Style = Ui.St("MutedText"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) });
            _area.Children.Add(new Border { Child = sp, Style = Ui.St("Card"), Margin = new Thickness(0, 0, 0, 8) });
        }

        Heading(L.S("What was measured", "O que foi medido"));
        var cards = new WrapPanel();
        cards.Children.Add(StatCard(L.S("Your router", "Seu roteador"), test.RouterStats));
        cards.Children.Add(StatCard(L.S("Internet (Cloudflare)", "Internet (Cloudflare)"), test.InternetStats));
        if (regions.Count > 0) cards.Children.Add(StatCard("CS2: " + RegionName(regions[0]), test.GameStats));
        _area.Children.Add(cards);
        if (regions.Count == 0) Say(L.S("Valve's server list could not be reached, so the game servers were not measured.", "Não deu para abrir a lista de servidores da Valve, então os servidores do jogo não foram medidos."));

        if (regions.Count > 1)
        {
            Heading(L.S("Counter-Strike 2 servers nearest to you", "Servidores do Counter-Strike 2 mais próximos de você"));
            foreach (var x in regions.Take(6)) Row(RegionName(x), Ms(x.Ping!.Value));
        }

        Heading(L.S("Your network card", "Sua placa de rede"));
        Row(L.S("Model", "Modelo"), a.Model);
        Row(L.S("Connection", "Conexão"), (a.Wifi ? "Wi-Fi" : L.S("Cable", "Cabo")) + $" · {Speed(a.LinkMbps)}" + (a.MaxMbps is { } m && !a.Wifi ? L.S($" (card supports {Speed(m)})", $" (a placa aceita {Speed(m)})") : ""));
        Row("Driver", $"{a.Provider} {a.DriverVersion}" + (a.DriverDate is { } d ? $" · {d.ToString("d", L.Culture)}" : ""));
        if (mtu is not null) Row(L.S("Largest packet that gets through", "Maior pacote que passa"), $"{mtu} bytes");

        ShowComparison(test);
    }

    private void ShowComparison(SavedTest now)
    {
        Heading(L.S("Before and after", "Antes e depois"));
        var before = ReadBefore();
        if (before is null)
            Say(L.S("Save this test, change one thing (a tweak, the cable, the router), then diagnose again. OUROBOROS will say whether anything really changed.",
                "Guarde este teste, mude uma coisa só (um ajuste, o cabo, o roteador) e diagnostique de novo. O OUROBOROS diz se algo mudou de verdade."));
        else if (before.AdapterId != now.AdapterId || before.GameServer != now.GameServer || before.Router != now.Router)
            Say(L.S($"The saved test ({before.At.ToString("g", L.Culture)}) used another connection or server, so the two cannot be compared fairly. Save this one as the new \"before\".",
                $"O teste guardado ({before.At.ToString("g", L.Culture)}) usou outra conexão ou servidor, então a comparação não seria justa. Guarde este como o novo \"antes\"."));
        else
        {
            Say(L.S($"Compared with the test saved on {before.At.ToString("g", L.Culture)}:", $"Comparado com o teste guardado em {before.At.ToString("g", L.Culture)}:"));
            void Compare(string name, PingStats? b, PingStats? a)
            {
                if (b is not { Received: > 0 } || a is not { Received: > 0 }) return;
                Row($"{name}: ping {Ms(b.Median)} → {Ms(a.Median)}", Word(PingComparison.Latency(b, a)));
                Row($"{name}: jitter {Ms(b.Jitter)} → {Ms(a.Jitter)}", Word(PingComparison.Jitter(b, a)));
                Row($"{name}: {L.S("loss", "perda")} {Pct(b.LossPercent)} → {Pct(a.LossPercent)}", Word(PingComparison.Loss(b, a)));
            }
            Compare(L.S("Router", "Roteador"), before.RouterStats, now.RouterStats);
            Compare("Internet", before.InternetStats, now.InternetStats);
            Compare("CS2", before.GameStats, now.GameStats);
            Say(L.S("\"No clear difference\" means the change is no larger than the normal variation inside the tests. Repeat the test at the same time of day to be sure.",
                "\"Sem diferença clara\" quer dizer que a mudança não passou da variação normal dos próprios testes. Repita no mesmo horário para ter certeza."));
        }
        var save = Ui.Button(before is null ? L.S("Save this test as \"before\"", "Guardar este teste como \"antes\"") : L.S("Replace the \"before\" with this test", "Trocar o \"antes\" por este teste"), () => { });
        save.HorizontalAlignment = HorizontalAlignment.Left;
        save.Margin = new Thickness(0, 8, 0, 0);
        save.Click += (_, _) =>
        {
            File.WriteAllText(BeforePath, JsonSerializer.Serialize(now));
            save.Content = L.S("Saved", "Guardado");
            save.IsEnabled = false;
        };
        _area.Children.Add(save);
    }

    private static SavedTest? ReadBefore()
    {
        try { return File.Exists(BeforePath) ? JsonSerializer.Deserialize<SavedTest>(File.ReadAllText(BeforePath)) : null; }
        catch (Exception e) when (e is JsonException or IOException) { return null; }
    }

    private static string Word(Verdict v) => v switch
    {
        Verdict.Better => L.S("better", "melhorou"), Verdict.Worse => L.S("worse", "piorou"), _ => L.S("no clear difference", "sem diferença clara")
    };

    private static (string Title, string Advice) Explain(Finding f) => f.Kind switch
    {
        FindingKind.AllGood => (L.S("Your connection is healthy right now", "Sua conexão está boa agora"),
            L.S("No loss or instability was found. If it only lags at certain times, run this again while it is lagging, and try the test with the connection in use.",
                "Não achei perda nem instabilidade. Se o lag só aparece às vezes, repita o teste no momento do atraso e faça o teste com a internet em uso.")),
        FindingKind.NoReply => (L.S("The internet did not answer", "A internet não respondeu"),
            L.S("Check whether sites open. A firewall or VPN can also block this test.", "Veja se os sites abrem. Um firewall ou uma VPN também pode bloquear este teste.")),
        FindingKind.LinkBelowCapacity => (L.S($"The cable is connected at {Speed(f.A)}, but your card supports {Speed(f.B)}", $"O cabo está conectado a {Speed(f.A)}, mas sua placa aceita {Speed(f.B)}"),
            L.S("Usually an old or damaged cable, or a slower port on the router. Try a Cat5e or better cable and another port. It limits downloads; it only affects games when the connection is busy.",
                "Costuma ser cabo antigo ou com defeito, ou uma porta mais lenta no roteador. Teste um cabo Cat5e ou melhor e outra porta. Isso limita downloads; só atrapalha o jogo quando a internet está em uso.")),
        FindingKind.RouterLoss => (L.S($"Packets are lost inside your home ({Pct(f.A)})", $"Pacotes se perdem dentro da sua casa ({Pct(f.A)})"),
            L.S("The problem is between this PC and the router. On Wi-Fi, use a cable or get closer. On cable, try another cable and port, then restart the router.",
                "O problema está entre este PC e o roteador. No Wi-Fi, use cabo ou chegue mais perto. No cabo, troque o cabo e a porta e reinicie o roteador.")),
        FindingKind.RouterSlow => (L.S($"The connection to your router is unstable (ping {Ms(f.A)}, jitter {Ms(f.B)})", $"A ligação com o roteador está instável (ping {Ms(f.A)}, jitter {Ms(f.B)})"),
            L.S("On Wi-Fi this is interference or distance: use a cable, or the 5 GHz network. On cable, see whether the router is overloaded and restart it.",
                "No Wi-Fi é interferência ou distância: use cabo ou a rede de 5 GHz. No cabo, veja se o roteador está sobrecarregado e reinicie ele.")),
        FindingKind.InternetLoss => (L.S($"Packets are lost after your router ({Pct(f.A)})", $"Pacotes se perdem depois do seu roteador ({Pct(f.A)})"),
            L.S("Your home network is fine. Restart the modem; if it continues, send this result to your provider.", "Sua rede de casa está boa. Reinicie o modem; se continuar, mostre este resultado para a operadora.")),
        FindingKind.InternetUnstable => (L.S($"Your internet is unstable (jitter {Ms(f.A)})", $"Sua internet está instável (jitter {Ms(f.A)})"),
            L.S("Someone may be using the connection: do the test with the connection in use. If nobody is, talk to your provider.", "Alguém pode estar usando a internet: faça o teste com a internet em uso. Se ninguém estiver, fale com a operadora.")),
        FindingKind.RouteLoss => (L.S($"Packets are lost on the way to the game ({Pct(f.A)})", $"Pacotes se perdem no caminho até o jogo ({Pct(f.A)})"),
            L.S("Your internet is fine; the route to this server is not. See the route and send it to your provider. Another server region may work better today.",
                "Sua internet está boa; a rota até este servidor, não. Veja a rota e mande para a operadora. Outra região pode estar melhor hoje.")),
        FindingKind.RouteUnstable => (L.S($"The way to the game is unstable (jitter {Ms(f.A)})", $"O caminho até o jogo está instável (jitter {Ms(f.A)})"),
            L.S("Your internet is fine; the route to this server varies. Try again later or use another server region.", "Sua internet está boa; a rota até este servidor varia. Tente mais tarde ou use outra região.")),
        FindingKind.FarServer => (L.S($"The nearest server is far away ({Ms(f.A)})", $"O servidor mais próximo está longe ({Ms(f.A)})"),
            L.S("This is distance and route. No Windows setting lowers it.", "Isso é distância e rota. Nenhum ajuste do Windows baixa.")),
        FindingKind.OnWifi => (L.S("You are on Wi-Fi", "Você está no Wi-Fi"),
            L.S("A cable is the most reliable improvement for online games.", "O cabo é a melhora mais garantida para jogar online.")),
        FindingKind.SmallPackets => (L.S($"Only small packets get through ({f.A:0} bytes)", $"Só passam pacotes pequenos ({f.A:0} bytes)"),
            L.S("Larger game packets may be cut or lost. A VPN is the usual cause: turn it off and test again.", "Pacotes maiores do jogo podem ser cortados ou perdidos. A causa comum é VPN: desligue e teste de novo.")),
        _ => (L.S($"The network card uses a generic driver, {f.A:0} years old", $"A placa de rede usa um driver genérico de {f.A:0} anos"),
            L.S("It works, and updating rarely changes ping. If the connection drops, install the driver from your motherboard's or PC maker's site.",
                "Ele funciona, e atualizar raramente muda o ping. Se a conexão cai, instale o driver do site do fabricante da placa-mãe ou do PC.")),
    };

    // ---------- connection in use (bufferbloat) ----------

    private Task LoadAsync(CancellationToken ct)
    {
        Say(L.S("Many games lag only when someone downloads or uploads: the router's queue fills up and your packets wait in it. This test shows whether that happens to you.",
            "Muitas vezes o jogo só dá lag quando alguém baixa ou envia algo: a fila do roteador enche e seus pacotes esperam nela. Este teste mostra se isso acontece com você."));
        Say(L.S("1. Press Start and wait 8 seconds without using the internet.\n2. When asked, run any speed test or download a big file.\n3. The test ends by itself after 60 seconds. The speed test uses data: avoid it on a limited plan.",
            "1. Aperte Começar e espere 8 segundos sem usar a internet.\n2. Quando pedir, rode qualquer teste de velocidade ou baixe um arquivo grande.\n3. O teste acaba sozinho em 60 segundos. O teste de velocidade gasta dados: evite em plano limitado."));
        var row = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        row.Children.Add(Ui.Button(L.S("Start", "Começar"), () => _ = StartAsync(WatchAsync), "Primary"));
        _area.Children.Add(row);
        return Task.CompletedTask;
    }

    private async Task WatchAsync(CancellationToken ct)
    {
        if (Adapter(this) is not { } a) return;
        var status = Status(L.S("Do not use the internet yet…", "Não use a internet ainda…"));
        var live = Ui.Muted("");
        _area.Children.Add(live);
        var open = Ui.Button(L.S("Open a speed test in the browser", "Abrir um teste de velocidade no navegador"), () => OpenUrl("https://www.speedtest.net"));
        open.HorizontalAlignment = HorizontalAlignment.Left;
        open.Margin = new Thickness(0, 10, 0, 0);
        open.Visibility = Visibility.Collapsed;
        _area.Children.Add(open);
        var clock = Stopwatch.StartNew();
        var progress = new Progress<LoadSample>(s =>
        {
            if (ct.IsCancellationRequested) return;
            if (clock.Elapsed.TotalSeconds > 8 && open.Visibility != Visibility.Visible)
            {
                status.Text = L.S("Now run a speed test or a big download.", "Agora rode um teste de velocidade ou um download grande.");
                open.Visibility = Visibility.Visible;
            }
            var left = Math.Max(0, 60 - (int)clock.Elapsed.TotalSeconds);
            live.Text = $"{(s.Ping is { } p ? "ping " + Ms(p) : "ping —")} · {L.S("download", "download")} {Speed(s.DownMbps)} · upload {Speed(s.UpMbps)} · {L.S($"{left} s left", $"faltam {left} s")}";
        });
        var samples = await NetworkProbe.WatchLoad(a.Id, NetworkProbe.InternetTarget, TimeSpan.FromSeconds(60), progress, ct);
        ct.ThrowIfCancellationRequested();
        ShowLoad(LoadResult.From(samples), a);
    }

    internal void ShowLoad(LoadResult? r, ActiveAdapter a)
    {
        _area.Children.Clear();
        if (r is null)
        {
            Say(L.S("Nothing can be concluded: the connection was not quiet at the start, or was not used enough afterwards. Try again and run the speed test when asked.",
                "Não dá para concluir: a internet não ficou parada no começo ou não foi usada o bastante depois. Tente de novo e rode o teste de velocidade quando pedir."), "Warning");
            return;
        }
        var (tone, title, advice) = r.Grade switch
        {
            LoadGrade.Good => ("Success", L.S("Your ping holds up well when the internet is in use", "Seu ping aguenta bem quando a internet está em uso"),
                L.S("The router's queue is not a cause of lag for you.", "A fila do roteador não é causa de lag para você.")),
            _ when r.LossIsTheProblem => (r.Grade == LoadGrade.Fair ? "Warning" : "Danger", L.S("Packets are lost when the internet is in use", "Pacotes se perdem quando a internet está em uso"),
                L.S("Your ping stays low, but the busy connection drops packets. In a game this feels like stutter or shots that do not register. No Windows setting fixes it.",
                    "Seu ping continua baixo, mas a conexão cheia descarta pacotes. No jogo isso parece travada ou tiro que não conta. Nenhum ajuste do Windows resolve.")),
            LoadGrade.Fair => ("Warning", L.S("Your ping rises a little when the internet is in use", "Seu ping sobe um pouco quando a internet está em uso"),
                L.S("You may notice it in competitive matches while someone downloads.", "Você pode sentir em partidas competitivas enquanto alguém baixa algo.")),
            _ => ("Danger", L.S("Your ping rises a lot when the internet is in use", "Seu ping sobe muito quando a internet está em uso"),
                L.S("This is a likely cause of lag at home, and no Windows setting fixes it.", "Esta é uma causa provável de lag na sua casa, e nenhum ajuste do Windows resolve."))
        };
        _area.Children.Add(new TextBlock { Text = title, Style = Ui.St("H2"), Foreground = Ui.Br(tone), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0) });
        Say(advice);
        var cards = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
        cards.Children.Add(Card(Ms(r.IdlePing), L.S("ping with the internet quiet", "ping com a internet parada")));
        cards.Children.Add(r.DownPing is { } d ? Card(Ms(d), L.S("ping while downloading", "ping durante o download"), L.S($"peak {Speed(r.PeakDown)}", $"pico de {Speed(r.PeakDown)}")) : Card("—", L.S("ping while downloading", "ping durante o download"), L.S("not enough download", "download insuficiente")));
        cards.Children.Add(r.UpPing is { } u ? Card(Ms(u), L.S("ping while uploading", "ping durante o upload"), L.S($"peak {Speed(r.PeakUp)}", $"pico de {Speed(r.PeakUp)}")) : Card("—", L.S("ping while uploading", "ping durante o upload"), L.S("not enough upload", "upload insuficiente")));
        _area.Children.Add(cards);
        if (r.BusyLossPercent >= 2) Say(L.S($"{Pct(r.BusyLossPercent)} of the pings were lost while the connection was busy.", $"{Pct(r.BusyLossPercent)} dos pings se perderam com a internet em uso."));
        if (!a.Wifi && a.MaxMbps > a.LinkMbps && Math.Max(r.PeakDown, r.PeakUp) > a.LinkMbps * 0.85)
            Say(L.S($"Start with the cable: it is connected at {Speed(a.LinkMbps)} and the test filled it completely. Your card supports {Speed(a.MaxMbps!.Value)}. Try a Cat5e or better cable and another router port, then test again.",
                $"Comece pelo cabo: ele está conectado a {Speed(a.LinkMbps)} e o teste usou tudo. Sua placa aceita {Speed(a.MaxMbps!.Value)}. Teste um cabo Cat5e ou melhor e outra porta do roteador, e depois repita o teste."), "Warning");
        if (r.Grade != LoadGrade.Good)
            Say(L.S("How to fix it, in the router: look for SQM, Smart Queue, CAKE or FQ-CoDel and set it to about 90% of your measured speed. If your router has only \"QoS\", limit the speed of the devices that download. Without either option: pause downloads and cloud backups while you play.",
                "Como resolver, no roteador: procure SQM, Smart Queue, CAKE ou FQ-CoDel e ajuste para uns 90% da velocidade medida. Se ele só tiver \"QoS\", limite a velocidade dos aparelhos que baixam. Sem nenhuma dessas opções: pause downloads e backups na nuvem enquanto joga."));
    }

    // ---------- DNS ----------

    private async Task DnsAsync(CancellationToken ct)
    {
        if (Adapter(this) is not { } a) return;
        Status(L.S("Asking each DNS service for the same 8 sites, 4 times…", "Perguntando os mesmos 8 sites a cada serviço de DNS, 4 vezes…"));
        var mine = a.DnsServers.FirstOrDefault();
        // One after another: at the same time they would compete with each other.
        var current = mine is null ? null : await NetworkProbe.TimeDns(L.S("Your current DNS", "Seu DNS atual"), mine, ct);
        var others = new List<DnsResult>();
        foreach (var p in GeneratedTweaks.DnsProviders) others.Add(await NetworkProbe.TimeDns(p.Name, p.First, ct));
        ShowDns(a, current, others);
    }

    internal void ShowDns(ActiveAdapter a, DnsResult? current, List<DnsResult> others)
    {
        _area.Children.Clear();
        var inUse = GeneratedTweaks.DnsProviders.FirstOrDefault(p => a.DnsServers.Any(s => p.Ipv4.Split(',').Contains(s)))?.Name;
        var faster = NetworkProbe.ClearlyFaster(current, others.Where(o => o.Name != inUse));
        Say(faster is null
            ? L.S("No other DNS is faster by enough to notice. There is no reason to change it for speed.", "Nenhum outro DNS é mais rápido a ponto de você sentir. Não há motivo para trocar por velocidade.")
            : L.S($"{faster.Name} answered clearly faster than your current DNS. Sites may start opening sooner.", $"{faster.Name} respondeu claramente mais rápido que o seu DNS atual. Os sites podem começar a abrir antes."));
        Say(L.S("DNS does not change your ping in a match: the game is already connected by then.", "O DNS não muda seu ping na partida: o jogo já está conectado nessa hora."));
        var rows = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
        string Time(DnsResult r) => r.Median is { } m ? Ms(m) + (r.Answered < r.Sent ? L.S($" · {r.Sent - r.Answered} of {r.Sent} failed", $" · {r.Sent - r.Answered} de {r.Sent} falharam") : "") : L.S("no reply", "sem resposta");
        void Line(string name, string time, Button? button)
        {
            var d = new DockPanel { Margin = new Thickness(0, 4, 0, 4), MinHeight = 34 };
            if (button is not null) { DockPanel.SetDock(button, Dock.Right); button.Margin = new Thickness(14, 0, 0, 0); d.Children.Add(button); }
            var v = new TextBlock { Text = time, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(v, Dock.Right);
            d.Children.Add(v);
            d.Children.Add(new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center });
            rows.Children.Add(d);
        }
        if (current is not null) Line(current.Name + (inUse is null ? "" : $" ({inUse})"), Time(current), null);
        foreach (var o in others)
            Line(o.Name, Time(o), o.Name == inUse || o.Median is null ? null : Ui.Button(L.S("Use", "Usar"), () => UseDns(a, o.Name)));
        _area.Children.Add(rows);

        var row = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        var flush = Ui.Button(L.S("Clear DNS cache", "Limpar cache de DNS"), Flush);
        flush.ToolTip = L.S("Fixes sites that do not open after a DNS change. Safe: Windows rebuilds the cache.", "Resolve sites que não abrem depois de mudar o DNS. Seguro: o Windows refaz o cache.");
        flush.Margin = new Thickness(0, 0, 8, 0);
        row.Children.Add(flush);
        if (AppliedDns() is { Length: > 0 } applied)
            row.Children.Add(Ui.Button(L.S("Go back to my previous DNS", "Voltar ao meu DNS de antes"), () => { if (Changes.Restore(applied)) _ = StartAsync(DnsAsync); }));
        _area.Children.Add(row);
    }

    private static string[] AppliedDns() => AppState.Engine.Applied.Keys.Where(k => k.StartsWith("dns:", StringComparison.Ordinal)).ToArray();

    private void UseDns(ActiveAdapter a, string provider)
    {
        var id = GeneratedTweaks.DnsId(a.Id, provider, a.HasIpv6);
        if (AppState.Engine.TryGet(id) is not { } t) return;
        if (!Dialog.Confirm(L.T(t.Name), L.T(t.Description) + "\n\n" + L.T(t.Benefits) + "\n\n" + L.S("Possible disadvantages: ", "Possíveis desvantagens: ") + L.T(t.Drawbacks)
                + "\n\n" + L.S("You can go back in the Restore Center.", "Você pode voltar atrás na Central de Restauração."), L.S("Use this DNS", "Usar este DNS"))) return;
        if (!Changes.EnsureAdmin(true)) return;
        // Undo a DNS chosen earlier first, so that the stored original is always the user's own.
        if (AppliedDns() is { Length: > 0 } old && !Changes.Restore(old)) return;
        if (Changes.Apply([id])) { DnsFlushResolverCache(); _ = StartAsync(DnsAsync); }
    }

    [System.Runtime.InteropServices.DllImport("dnsapi.dll")] private static extern bool DnsFlushResolverCache();

    private static void Flush()
    {
        var ok = DnsFlushResolverCache();
        AppState.Log("dns flush " + ok);
        Dialog.Info(L.S("DNS cache", "Cache de DNS"), ok ? L.S("DNS cache cleared.", "Cache de DNS limpo.") : L.S("Windows refused to clear the DNS cache.", "O Windows recusou limpar o cache de DNS."));
    }

    // ---------- route ----------

    private async Task RouteAsync(CancellationToken ct)
    {
        Status(L.S("Following the way to the nearest Counter-Strike 2 server…", "Seguindo o caminho até o servidor mais próximo do Counter-Strike 2…"));
        var region = (await NetworkProbe.GameRegions(ct)).FirstOrDefault();
        var hops = await NetworkProbe.Route(region?.Address ?? NetworkProbe.InternetTarget, ct);
        ShowRoute(region is null ? "Internet (Cloudflare)" : "CS2: " + RegionName(region), region?.Address ?? NetworkProbe.InternetTarget, hops);
    }

    internal void ShowRoute(string name, string target, List<RouteHop> hops)
    {
        _area.Children.Clear();
        _area.Children.Add(new TextBlock { Text = name, Style = Ui.St("H2"), Margin = new Thickness(0, 0, 0, 6) });
        if (hops.Count == 0) { Say(L.S("No router on the way answered.", "Nenhum roteador do caminho respondeu."), "Warning"); return; }
        foreach (var h in hops)
            Row($"{h.Number}. {h.Address ?? L.S("does not answer (normal)", "não responde (normal)")}" + (h.Address == target ? L.S("  (server)", "  (servidor)") : h.Number == 1 && h.Address is not null ? L.S("  (your router)", "  (seu roteador)") : ""),
                h.Ping is { } p ? Ms(p) : "—", h.Address == target);
        Say(L.S("Routers often answer late or not at all because replying is not their priority. Only a rise that continues to the last line shows a problem.",
            "É comum um roteador responder tarde ou não responder, porque isso não é prioridade para ele. Só é problema quando o aumento continua até a última linha."));
        var copy = Ui.Button(L.S("Copy to send to my provider", "Copiar para mandar à operadora"), () => { });
        copy.HorizontalAlignment = HorizontalAlignment.Left;
        copy.Margin = new Thickness(0, 10, 0, 0);
        copy.Click += (_, _) =>
        {
            var text = $"{name} ({target}) · {DateTime.Now.ToString("g", L.Culture)}\n" + string.Join("\n", hops.Select(h => $"{h.Number,2}  {h.Address ?? "*",-16} {(h.Ping is { } p ? Ms(p) : "*")}"));
            try { Clipboard.SetText(text); copy.Content = L.S("Copied", "Copiado"); }
            catch (System.Runtime.InteropServices.ExternalException) { copy.Content = L.S("The clipboard is busy. Try again.", "A área de transferência está ocupada. Tente de novo."); }
        };
        _area.Children.Add(copy);
    }

    // ---------- backup and reset ----------

    private Task BackupAsync(CancellationToken ct)
    {
        Say(L.S("A backup keeps your DNS, the options of each network card and TCP auto-tuning. It never contains Wi-Fi passwords.", "O backup guarda seu DNS, as opções de cada placa de rede e o Auto-Tuning do TCP. Ele nunca contém senhas de Wi-Fi."));
        var row = new WrapPanel { Margin = new Thickness(0, 10, 0, 6) };
        Button Add(string label, Action click, string? style = null) { var b = Ui.Button(label, click, style); b.Margin = new Thickness(0, 0, 8, 8); row.Children.Add(b); return b; }
        Add(L.S("Make a backup now", "Fazer backup agora"), () => { MakeBackup(); _ = StartAsync(BackupAsync); }, "Primary");
        Add(L.S("Reset the Windows network…", "Resetar a rede do Windows…"), Reset);
        _area.Children.Add(row);
        var files = Directory.Exists(BackupDir) ? Directory.GetFiles(BackupDir, "*.json").OrderDescending().Take(8).ToList() : [];
        if (files.Count == 0) { Say(L.S("No backup yet.", "Nenhum backup ainda.")); return Task.CompletedTask; }
        Heading(L.S("Backups", "Backups"));
        foreach (var f in files)
        {
            var d = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
            var b = Ui.Button(L.S("Restore…", "Restaurar…"), () => RestoreBackup(f));
            DockPanel.SetDock(b, Dock.Right);
            d.Children.Add(b);
            d.Children.Add(new TextBlock { Text = File.GetLastWriteTime(f).ToString("g", L.Culture), VerticalAlignment = VerticalAlignment.Center });
            _area.Children.Add(d);
        }
        return Task.CompletedTask;
    }

    private static string MakeBackup()
    {
        Directory.CreateDirectory(BackupDir);
        var path = Path.Combine(BackupDir, $"network-{DateTime.Now:yyyyMMdd-HHmmss}.json");
        NetworkBackup.Capture().Save(path);
        AppState.Log("network backup saved");
        return path;
    }

    private void RestoreBackup(string path)
    {
        NetworkBackup backup; List<NetworkBackup.Difference> diff;
        try { backup = NetworkBackup.Load(path); diff = backup.Differences(); }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException) { Dialog.Info(L.S("Backup", "Backup"), e.Message); return; }
        var fixedIp = backup.Adapters.Where(a => a.FixedIp.Length > 0).Select(a => $"{a.Model}: {string.Join(", ", a.FixedIp)}").ToList();
        var note = fixedIp.Count == 0 ? "" : "\n\n" + L.S("This backup has a fixed IP address. Type it in again by hand if you need it:", "Este backup tem um IP fixo. Digite de novo à mão se precisar dele:") + "\n" + string.Join("\n", fixedIp);
        if (diff.Count == 0) { Dialog.Info(L.S("Backup", "Backup"), L.S("The network is already the same as in this backup.", "A rede já está igual a este backup.") + note); return; }
        static string Show(string? v) => v is null ? L.S("automatic", "automático") : v.Trim('|').Replace("|", ", ").Replace(",", ", ").Replace(",  ", ", ");
        var list = string.Join("\n", diff.Select(x => $"• {x.Adapter} · {x.Setting}: {Show(x.Now)} → {Show(x.Saved)}"));
        if (!Dialog.Confirm(L.S("Restore this backup?", "Restaurar este backup?"), L.S("These settings go back to the saved values. A backup of how they are now is made first.", "Estas configurações voltam aos valores guardados. Antes, é feito um backup de como estão agora.") + "\n\n" + list + note, L.S("Restore", "Restaurar"))) return;
        if (!Changes.EnsureAdmin(true)) return;
        MakeBackup();
        var errors = new List<string>();
        foreach (var x in diff) try { x.Write(); } catch (Exception e) { errors.Add($"{x.Setting}: {e.Message}"); }
        AppState.Store.AppendHistory(errors.Count == 0 ? "network-backup-restored" : "network-backup-failed", Path.GetFileName(path), string.Join("; ", errors));
        Changes.NotifyChanged();
        Dialog.Info(L.S("Backup", "Backup"), errors.Count == 0 ? L.S("The backup was restored. Network card options take effect after you restart Windows.", "O backup foi restaurado. As opções da placa valem depois de reiniciar o Windows.") : string.Join("\n", errors));
        _ = StartAsync(BackupAsync);
    }

    private static void Reset()
    {
        if (!Dialog.Confirm(L.S("Reset the Windows network", "Resetar a rede do Windows"),
                L.S("This is a repair for a connection that does not work, not an optimization. Windows removes and reinstalls every network card and restarts.\n\nYou lose saved Wi-Fi networks and passwords, VPNs, fixed IP addresses and DNS. It cannot be undone.\n\nOUROBOROS makes a backup first and then opens the Windows page. Nothing is reset until you confirm there.",
                    "Isto é um conserto para conexão que não funciona, não uma otimização. O Windows remove e reinstala todas as placas de rede e reinicia.\n\nVocê perde redes e senhas de Wi-Fi salvas, VPNs, IP fixo e DNS. Não dá para desfazer.\n\nO OUROBOROS faz um backup antes e abre a página do Windows. Nada é resetado até você confirmar lá."),
                L.S("Back up and open Windows", "Fazer backup e abrir o Windows"), danger: true)) return;
        MakeBackup();
        OpenUrl(AppState.Windows.Build >= 22000 ? "ms-settings:network-advancedsettings" : "ms-settings:network-status");
    }

    private static void OpenUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (System.ComponentModel.Win32Exception e) { Dialog.Info(L.S("Could not open", "Não deu para abrir"), url + "\n\n" + e.Message); }
    }
}
