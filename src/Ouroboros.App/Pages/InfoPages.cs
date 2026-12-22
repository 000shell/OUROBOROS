using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Ouroboros.App.Infrastructure;
using Ouroboros.Core.Detection;
using Ouroboros.Core.Platform;

namespace Ouroboros.App.Pages;

public sealed class DashboardPage : UserControl
{
    private static readonly (int Level, string Key, string En, string Pt, string EnDesc, string PtDesc, string Tone)[] Presets =
    [
        (Optimizer.Basic, "Basic", "Basic", "Básico", "Safe everyday changes: privacy, debloat, mouse and display.", "Mudanças seguras do dia a dia: privacidade, limpeza do Windows, mouse e tela.", "Success"),
        (Optimizer.Balanced, "Balanced", "Balanced", "Equilibrado", "Basic plus game and driver settings that help on most PCs.", "Básico mais ajustes de jogo e driver que ajudam na maioria dos PCs.", "Accent"),
        (Optimizer.Extreme, "Extreme", "Extreme", "Extremo", "Everything, including experimental changes. Test your games after.", "Tudo, inclusive mudanças experimentais. Teste seus jogos depois.", "Warning"),
    ];

    private readonly StackPanel _body;
    private readonly Action<string> _navigate;
    private int _score;

    public DashboardPage(Action<string> navigate)
    {
        _navigate = navigate;
        var (root, body, _) = Ui.Page("Dashboard", "This PC as OUROBOROS sees it, and what needs your attention.");
        _body = body;
        Content = root;
        Changes.Changed += Render;
        Unloaded += (_, _) => Changes.Changed -= Render;
        Render();
    }

    /// <summary>Rebuilt after every change: the score, the presets and the counts all depend on what is applied.</summary>
    private void Render()
    {
        var body = _body;
        var navigate = _navigate;
        body.Children.Clear();
        var hw = AppState.Hardware;
        var win = AppState.Windows;
        var items = Optimizer.Items();
        var score = Optimizer.Score(items);
        var pending = Optimizer.Pending(items, Optimizer.Balanced);
        var tone = score >= 85 ? "Success" : score >= 50 ? "Accent" : "Warning";

        // Hero: score ring + headline + quick tiles.
        var hero = new Grid();
        hero.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        hero.ColumnDefinitions.Add(new ColumnDefinition());
        var gauge = new TextBlock { Text = $"{score}%", FontFamily = (System.Windows.Media.FontFamily)Application.Current.Resources["DisplayFont"], FontSize = 48, FontWeight = FontWeights.SemiBold, Foreground = Ui.Br(tone), MinWidth = 140, VerticalAlignment = VerticalAlignment.Center };
        Anim.CountUp(gauge, score, v => $"{Math.Round(v)}%", from: _score);
        _score = score;
        hero.Children.Add(gauge);
        var head = new StackPanel { Margin = new Thickness(26, 6, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(head, 1);
        head.Children.Add(new TextBlock { Text = L.S("PC optimization", "Otimização do PC"), Style = Ui.St("Label"), FontSize = 11.5 });
        head.Children.Add(new TextBlock
        {
            Text = score >= 100 ? L.S("Your PC is fully optimized", "Seu PC está totalmente otimizado") : L.S($"Your PC is {score}% optimized", $"Seu PC está {score}% otimizado"),
            Style = Ui.St("H1"), FontSize = 27, Margin = new Thickness(0, 4, 0, 4)
        });
        head.Children.Add(new TextBlock
        {
            Text = pending.Count == 0 ? L.S("Nothing recommended is left to do.", "Não falta nada recomendado.")
                : L.S($"{pending.Count} recommended improvements found for this PC.", $"{pending.Count} melhorias recomendadas encontradas para este PC."),
            Style = Ui.St("MutedText"), FontSize = 14
        });
        if (pending.Count > 0)
        {
            var go = Ui.Button(L.S("Apply recommended", "Aplicar recomendadas"), () => Changes.Apply(pending.Select(i => i.Tweak.Id).ToList()), "Primary");
            go.Margin = new Thickness(0, 14, 0, 0);
            head.Children.Add(go);
        }
        hero.Children.Add(head);
        body.Children.Add(new Border { Child = hero, Style = Ui.St("Panel"), Padding = new Thickness(24) });

        var tiles = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
        var junk = Ui.Tile("Cleanup", "Warning", "…", L.S("junk files to delete", "de arquivos inúteis para apagar"), () => navigate("Cleanup"));
        var drivers = Ui.Tile("Drivers", "Accent", "…", L.S("drivers checked", "drivers verificados"), () => navigate("Drivers"));
        tiles.Children.Add(junk);
        tiles.Children.Add(drivers);
        tiles.Children.Add(Ui.Tile("Restore Center", "Success", engineCount(), L.S("changes applied (all reversible)", "alterações aplicadas (todas reversíveis)"), () => navigate("Restore Center")));
        tiles.Children.Add(Ui.Tile("Hardware", "Muted", $"{hw.RamBytes / 1073741824.0:0} GB", L.S("of memory", "de memória"), () => navigate("Hardware")));
        body.Children.Add(tiles);
        _ = FillAsync(junk, drivers);

        // Presets.
        body.Children.Add(Ui.H2(L.S("Optimize in one click", "Otimizar com um clique")));
        var presets = new UniformGrid { Columns = 3 };
        foreach (var p in Presets)
        {
            var todo = Optimizer.Pending(items, p.Level);
            var card = new StackPanel();
            var top = new StackPanel { Orientation = Orientation.Horizontal };
            top.Children.Add(Ui.IconBox(p.Key, p.Tone, 40));
            top.Children.Add(new TextBlock { Text = L.S(p.En, p.Pt), Style = Ui.St("H2"), Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
            card.Children.Add(top);
            card.Children.Add(new TextBlock { Text = L.S(p.EnDesc, p.PtDesc), Style = Ui.St("MutedText"), Margin = new Thickness(0, 10, 0, 10), MinHeight = 38 });
            card.Children.Add(new TextBlock
            {
                Text = todo.Count == 0 ? L.S("Already applied", "Já aplicado") : todo.Count == 1 ? L.S("1 change", "1 alteração") : L.S($"{todo.Count} changes", $"{todo.Count} alterações"),
                FontWeight = FontWeights.Bold, Foreground = Ui.Br(todo.Count == 0 ? "Success" : p.Tone), Margin = new Thickness(0, 0, 0, 10)
            });
            var btn = Ui.Button(L.S("Apply", "Aplicar"), () => Changes.Apply(todo.Select(i => i.Tweak.Id).ToList()), p.Level == Optimizer.Balanced ? "Primary" : null);
            btn.IsEnabled = todo.Count > 0;
            card.Children.Add(btn);
            presets.Children.Add(new Border { Child = card, Style = Ui.St("Card"), Margin = new Thickness(0, 0, 12, 0) });
        }
        body.Children.Add(presets);
        body.Children.Add(new TextBlock
        {
            Text = L.S("OUROBOROS never touches Defender, the firewall or Windows Update, and shows a preview first. Every change can be undone in the Restore Center.",
                       "O OUROBOROS nunca mexe no Defender, no firewall nem no Windows Update, e mostra uma prévia antes. Toda mudança pode ser desfeita na Central de restauração."),
            Style = Ui.St("MutedText"), FontSize = 12, Margin = new Thickness(0, 10, 0, 0)
        });

        // The workbench: every part of the PC as a drawn object; the count says what is left to improve there.
        var counts = pending.GroupBy(i => i.Tweak.Category).ToDictionary(g => g.Key, g => g.Count());
        body.Children.Add(Ui.H2(L.S("Your workbench", "Sua bancada")));
        var bench = new WrapPanel { Margin = new Thickness(-6, 0, -6, 0) };
        string[] parts = ["Gaming", "CPU & Power", "GPU", "Display", "Storage & Memory", "Visual Effects", "Windows", "Privacy", "Network",
                          "Mouse & Keyboard", "USB & HID", "Cleanup", "Startup", "Services", "Drivers"];
        foreach (var key in parts) bench.Children.Add(BenchTile(key, counts.GetValueOrDefault(key), navigate));
        body.Children.Add(bench);

        body.Children.Add(Ui.H2(L.S("This PC", "Este PC")));
        var gpu = hw.Gpus.Count > 0 ? string.Join(" + ", hw.Gpus.Select(g => g.Name)) : "Not detected";
        body.Children.Add(Ui.Panel(Ui.KeyValues(
        [
            ("Windows", $"{win.ProductName} {win.DisplayVersion} (build {win.Build}.{win.Ubr})"),
            ("Installation", win.Verdict),
            ("Processor", hw.CpuName),
            ("Graphics", gpu),
            ("Motherboard", $"{hw.BoardVendor} {hw.BoardModel}"),
            ("Network", hw.WiredActive ? "Ethernet connected" : hw.WirelessActive ? "Wi-Fi connected" : "No active connection detected"),
            ("Administrator rights", Elevation.IsElevated ? "Yes" : "No. Reading works; changes ask to restart as administrator."),
        ])));

        var reverted = AppState.Engine.FindReverted();
        if (reverted.Count > 0)
            body.Children.Add(Ui.Alert(L.S($"Windows reverted {reverted.Count} change(s).", $"O Windows desfez {reverted.Count} alteração(ões)."), "Warning",
                (L.S("Open Restore Center", "Abrir Central de restauração"), () => navigate("Restore Center"))));

        if (win.CustomizationSignals.Count > 0)
        {
            body.Children.Add(Ui.H2("Modified Windows"));
            body.Children.Add(Ui.Panel(Ui.KeyValues(win.CustomizationSignals.Select(s => ("Signal", s))
                .Concat(win.MissingComponents.Count > 0 ? [("Missing components", string.Join(", ", win.MissingComponents))] : [])
                .Concat(win.MissingServices.Count > 0 ? [("Missing standard services", string.Join(", ", win.MissingServices))] : []))));
        }

        static string engineCount() => AppState.Engine.Applied.Count.ToString();
    }

    private static async Task FillAsync(Border junk, Border drivers)
    {
        try
        {
            var r = await JunkScanner.Results;
            ((TextBlock)junk.Tag).Text = JunkScanner.Size(JunkScanner.JunkBytes(r));
            var d = await DriverScanner.Results;
            var old = d.Count(x => x.Status > 0);
            ((TextBlock)drivers.Tag).Text = old == 0 ? L.S("Up to date", "Em dia") : L.S($"{old} to check", $"{old} para ver");
            if (old > 0) ((TextBlock)drivers.Tag).Foreground = Ui.Br("Warning");
        }
        catch (Exception e) { AppState.Log("dashboard fill: " + e.Message); }
    }

    /// <summary>One object on the workbench: its illustration, its name and what is left to do there.</summary>
    private static Border BenchTile(string key, int pending, Action<string> navigate)
    {
        bool tweakPage = key is not ("Cleanup" or "Startup" or "Services" or "Drivers");
        var status = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        var (glyph, tone, text) = !tweakPage ? ("E76C", "Muted", L.S("Open", "Abrir"))
            : pending > 0 ? ("E734", "Warning", L.S($"{pending} to improve", $"{pending} para melhorar"))
            : ("E73E", "Success", L.S("Up to date", "Em dia"));
        status.Children.Add(new TextBlock { Text = ((char)Convert.ToInt32(glyph, 16)).ToString(), FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets"), FontSize = 10.5, Foreground = Ui.Br(tone), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        status.Children.Add(new TextBlock { Text = text, FontSize = 12, FontWeight = FontWeights.Bold, Foreground = Ui.Br(tone), VerticalAlignment = VerticalAlignment.Center });
        var spot = Ui.Spot(key, 56);
        spot.HorizontalAlignment = HorizontalAlignment.Left;
        var tile = new Border
        {
            Width = 172, Margin = new Thickness(6), Padding = new Thickness(16, 16, 14, 14), CornerRadius = new CornerRadius(20), Cursor = System.Windows.Input.Cursors.Hand,
            Background = Ui.Br("Surface"), BorderBrush = Ui.Br("Line"), BorderThickness = new Thickness(1),
            Child = new StackPanel
            {
                Children =
                {
                    spot,
                    new TextBlock { Text = L.T(key), FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 14, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.NoWrap },
                    status
                }
            }
        };
        System.Windows.Automation.AutomationProperties.SetName(tile, key);
        var rest = Ui.Br("Line");
        var lit = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x3A, 0x3D, 0x44));
        // Hover lifts the tile, press sinks it and springs back (animista translate + scale-down, back ease).
        var scale = new System.Windows.Media.ScaleTransform(1, 1);
        var lift = new System.Windows.Media.TranslateTransform();
        tile.RenderTransformOrigin = new Point(0.5, 0.5);
        tile.RenderTransform = new System.Windows.Media.TransformGroup { Children = { scale, lift } };
        void Scale(double to, double ms, System.Windows.Media.Animation.IEasingFunction ease)
        {
            scale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, Anim.To(to, ms, ease: ease));
            scale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, Anim.To(to, ms, ease: ease));
        }
        tile.MouseEnter += (_, _) => { tile.Background = Ui.Br("Raised"); tile.BorderBrush = lit; lift.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, Anim.To(-4, 220)); };
        tile.MouseLeave += (_, _) => { tile.Background = Ui.Br("Surface"); tile.BorderBrush = rest; lift.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, Anim.To(0, 260)); Scale(1, 260, Anim.Back); };
        tile.MouseLeftButtonDown += (_, _) => Scale(0.96, 90, Anim.Out);   // press feedback on mouse down, commit on up
        tile.MouseLeftButtonUp += (_, _) => { Scale(1, 280, Anim.Back); navigate(key); };
        return tile;
    }
}

public sealed class HardwarePage : UserControl
{
    public HardwarePage()
    {
        var (root, body, toolbar) = Ui.Page("Hardware", "What OUROBOROS detected. Serial numbers and IDs are never read.");
        toolbar.Children.Add(Ui.Button("Copy report", () =>
        {
            var text = string.Join("\n\n", AppState.Hardware.Sections.Select(s => s.Title + "\n" + string.Join("\n", s.Items.Select(i => $"  {i.Label}: {i.Value}"))));
            try { Clipboard.SetText(text); }
            catch (System.Runtime.InteropServices.COMException) { Dialog.Info(L.S("Could not copy", "Não foi possível copiar"), L.S("Another program is using the clipboard. Try again.", "Outro programa está usando a área de transferência. Tente de novo.")); }
        }));
        _refresh = Ui.Button("Refresh", () => _ = RedetectAsync());
        _refresh.Margin = new Thickness(8, 0, 0, 0);
        toolbar.Children.Add(_refresh);
        _body = body;
        Content = root;
        Render();
        // A change made here (refresh rate, network power, policies) can make the first detection out of date.
        if (AppState.DetectionStale) _ = RedetectAsync();
    }

    private readonly StackPanel _body;
    private readonly Button _refresh;

    private async Task RedetectAsync()
    {
        _refresh.IsEnabled = false;
        try { await Task.Run(AppState.Redetect); }
        catch (Exception e) { AppState.Log("redetect: " + e.Message); }
        _refresh.IsEnabled = true;
        Render();
    }

    private void Render()
    {
        var body = _body;
        body.Children.Clear();
        foreach (var s in AppState.Hardware.Sections)
        {
            body.Children.Add(Ui.H2(s.Title));
            body.Children.Add(Ui.Panel(Ui.KeyValues(s.Items.Select(i => (i.Label, i.Value)))));
        }
        var w = AppState.Windows;
        body.Children.Add(Ui.H2("Windows"));
        body.Children.Add(Ui.Panel(Ui.KeyValues(
        [
            ("Product", w.ProductName), ("Edition", w.Edition), ("Version", $"{w.DisplayVersion} (build {w.Build}.{w.Ubr})"),
            ("Supported build", w.BuildSupported ? "Yes" : "No"),
            ("Customization", w.Verdict),
            ("Policy values set", w.PolicyValueCount.ToString()),
        ])));
    }
}

public sealed class SettingsPage : UserControl
{
    public SettingsPage()
    {
        var (root, body, _) = Ui.Page("Settings", "How OUROBOROS protects your system before changes.");
        var s = AppState.Settings;
        var rp = new CheckBox { Content = "Create a System Restore point before the first change of each session", IsChecked = s.RestorePointBeforeChanges, Margin = new Thickness(0, 4, 0, 8) };
        rp.Click += (_, _) => { s.RestorePointBeforeChanges = rp.IsChecked == true; AppState.SaveSettings(); };
        var sn = new CheckBox { Content = "Take an OUROBOROS snapshot before the first change of each session", IsChecked = s.SnapshotBeforeChanges, Margin = new Thickness(0, 4, 0, 8) };
        sn.Click += (_, _) => { s.SnapshotBeforeChanges = sn.IsChecked == true; AppState.SaveSettings(); };
        body.Children.Add(rp);
        body.Children.Add(sn);
        body.Children.Add(Ui.Muted("Windows creates at most one restore point every 24 hours by default. If it skips one, OUROBOROS tells you and the per-setting originals still allow undo."));

        body.Children.Add(Ui.H2("Language"));
        var langs = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var (code, label) in new[] { ("en", "English"), ("pt", "Português (Brasil)") })
        {
            var rb = new RadioButton { Content = label, GroupName = "lang", IsChecked = (code == "pt") == L.Pt, Margin = new Thickness(0, 4, 24, 4) };
            rb.Checked += (_, _) => ((MainWindow)Application.Current.MainWindow).SetLanguage(code);
            langs.Children.Add(rb);
        }
        body.Children.Add(langs);

        body.Children.Add(Ui.H2("Data"));
        body.Children.Add(Ui.Panel(Ui.KeyValues(
        [
            ("App data folder", AppState.Store.Root),
            ("Contents", "applied.json (changes and their original values), snapshots, journal, history.jsonl, logs, settings.json"),
            ("Network use", "Only when you press \"Test connection\" on the Network page (a ping to well-known servers) or open a link. OUROBOROS sends no telemetry and has no account."),
        ])));
        body.Children.Add(Ui.Button("Open app data folder", () => Process.Start(new ProcessStartInfo(AppState.Store.Root) { UseShellExecute = true })));

        body.Children.Add(Ui.H2("About"));
        body.Children.Add(Ui.Muted($"OUROBOROS {AppState.Version} · MIT License · Windows 10 and 11, x64"));
        Content = root;
    }
}

public sealed class DocsPage : UserControl
{
    private const string Repo = "https://github.com/000shell";

    public DocsPage()
    {
        var (root, body, _) = Ui.Page("Documentation", "Guides installed with OUROBOROS.");
        var dir = Path.Combine(AppContext.BaseDirectory, "docs");
        if (L.Pt && Directory.Exists(Path.Combine(dir, "pt-BR"))) dir = Path.Combine(dir, "pt-BR");
        if (!Directory.Exists(dir))
        {
            body.Children.Add(Ui.Muted("The documentation folder was not found next to OUROBOROS.exe. It is also available in the GitHub repository."));
        }
        else
        {
            foreach (var f in Directory.EnumerateFiles(dir, "*.md").Order())
            {
                var file = f;
                var b = Ui.Button(File.ReadLines(f).FirstOrDefault()?.TrimStart('#', ' ') ?? Path.GetFileName(f), () =>
                {
                    // Windows has no program for .md files by default, so open them as text.
                    Process.Start(new ProcessStartInfo("notepad.exe", $"\"{file}\"") { UseShellExecute = true });
                });
                b.HorizontalAlignment = HorizontalAlignment.Left;
                b.Margin = new Thickness(0, 0, 0, 8);
                body.Children.Add(b);
            }
        }
        body.Children.Add(Ui.H2("Project"));
        var link = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("GitHub"))
        {
            NavigateUri = new Uri(Repo), Foreground = Ui.Br("AccentHover"), TextDecorations = null, FontWeight = FontWeights.SemiBold, FontSize = 15
        };
        link.RequestNavigate += (_, e) => Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        link.MouseEnter += (_, _) => link.TextDecorations = TextDecorations.Underline;
        link.MouseLeave += (_, _) => link.TextDecorations = null;
        var repo = new TextBlock { Style = Ui.St("MutedText"), ToolTip = Repo };
        repo.Inlines.Add(new System.Windows.Documents.Run("Made by 000shell. Source code and releases on "));
        repo.Inlines.Add(link);
        body.Children.Add(Ui.Panel(repo));
        body.Children.Add(Ui.H2("Principles"));
        body.Children.Add(Ui.Muted(
            "• Every change is individual, explained and reversible.\n" +
            "• A tweak is never called \"Performance verified\" without repeatable lab measurements.\n" +
            "• Security features are never weakened automatically.\n" +
            "• OUROBOROS never loads drivers, never touches game memory and never injects into games."));
        Content = root;
    }
}

/// <summary>Driver age for the devices that matter. No internet lookup: the age is an indicator, with official links.</summary>
public sealed class DriversPage : UserControl
{
    public DriversPage()
    {
        var (root, body, toolbar) = Ui.Page("Drivers", L.S("Are your drivers up to date? Old drivers are the most common cause of stutter and crashes.",
            "Seus drivers estão em dia? Driver antigo é a causa mais comum de travadas e quedas."));
        toolbar.Children.Add(Ui.Button(L.S("Open Windows Update", "Abrir Windows Update"), () => Open("ms-settings:windowsupdate-optionalupdates"), "Primary"));
        if (AppState.Hardware.Gpus.Any(g => g.Name.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase)))
        {
            var nv = Ui.Button(L.S("NVIDIA drivers", "Drivers NVIDIA"), () => Open("https://www.nvidia.com/Download/index.aspx"));
            nv.Margin = new Thickness(8, 0, 0, 0);
            toolbar.Children.Add(nv);
        }
        if (AppState.Hardware.Gpus.Any(g => g.Name.Contains("AMD", StringComparison.OrdinalIgnoreCase) || g.Name.Contains("Radeon", StringComparison.OrdinalIgnoreCase)))
        {
            var amd = Ui.Button(L.S("AMD drivers", "Drivers AMD"), () => Open("https://www.amd.com/support/download/drivers.html"));
            amd.Margin = new Thickness(8, 0, 0, 0);
            toolbar.Children.Add(amd);
        }
        var refresh = Ui.Button("Refresh", () => { DriverScanner.Invalidate(); _ = FillAsync(body); });
        refresh.Margin = new Thickness(8, 0, 0, 0);
        toolbar.Children.Add(refresh);
        Content = root;
        _ = FillAsync(body);
    }

    private static void Open(string target)
    {
        try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); }
        catch (Exception e) { Dialog.Info("Could not open", e.Message); }
    }

    private static async Task FillAsync(StackPanel body)
    {
        body.Children.Clear();
        body.Children.Add(Ui.Muted(L.S("Reading installed drivers…", "Lendo os drivers instalados…")));
        var list = await DriverScanner.Results;
        body.Children.Clear();
        var old = list.Count(d => d.Status > 0);
        body.Children.Add(Ui.Alert(old == 0
                ? L.S($"All {list.Count} drivers were updated in the last 12 months.", $"Todos os {list.Count} drivers foram atualizados nos últimos 12 meses.")
                : L.S($"{old} of {list.Count} drivers are more than a year old. Check for updates.", $"{old} de {list.Count} drivers têm mais de um ano. Procure atualizações."),
            old == 0 ? "Success" : "Warning"));
        foreach (var g in list.GroupBy(d => d.Kind))
        {
            body.Children.Add(Ui.H2(L.T(g.Key)));
            foreach (var d in g)
            {
                var (label, tone) = d.Status switch
                {
                    0 => (L.S("Recent", "Recente"), "Success"),
                    1 => (L.S("May have an update", "Pode ter atualização"), "Warning"),
                    _ => d.Kind == "Graphics" && d.Manufacturer.Contains("Microsoft", StringComparison.OrdinalIgnoreCase)
                        ? (L.S("Generic driver: install the vendor's", "Driver genérico: instale o do fabricante"), "Danger")
                        : (L.S("Old", "Antigo"), "Danger"),
                };
                var row = new DockPanel();
                var badge = Ui.Badge(label, tone);
                badge.VerticalAlignment = VerticalAlignment.Center;
                DockPanel.SetDock(badge, Dock.Right);
                row.Children.Add(badge);
                var icon = Ui.IconBox(d.Kind == "Graphics" ? "GPU" : d.Kind == "Network" ? "Network" : d.Kind == "Audio" ? "Audio" : d.Kind == "Storage controller" ? "Storage" : "Drivers", tone, 34);
                icon.VerticalAlignment = VerticalAlignment.Center;
                row.Children.Add(icon);
                var txt = new StackPanel { Margin = new Thickness(14, 0, 0, 0) };
                txt.Children.Add(new TextBlock { Text = d.Device, FontWeight = FontWeights.Bold, FontSize = 14 });
                var age = d.Date is { } dt ? L.S($"{dt:yyyy-MM-dd} ({AgeText(d.AgeMonths, false)})", $"{dt:dd/MM/yyyy} ({AgeText(d.AgeMonths, true)})") : "?";
                txt.Children.Add(new TextBlock { Text = $"{d.Manufacturer} · {L.S("version", "versão")} {d.Version} · {age}", Style = Ui.St("MutedText") });
                row.Children.Add(txt);
                body.Children.Add(new Border { Child = row, Style = Ui.St("Card") });
            }
        }
        body.Children.Add(new TextBlock
        {
            Text = L.S("OUROBOROS does not contact any server, so it cannot see the newest version. The age is a hint: compare with the manufacturer's site or Windows Update.",
                       "O OUROBOROS não acessa nenhum servidor, então não vê a versão mais nova. A idade é uma pista: compare com o site do fabricante ou o Windows Update."),
            Style = Ui.St("MutedText"), FontSize = 12, Margin = new Thickness(0, 12, 0, 0)
        });
    }

    private static string AgeText(int months, bool pt) => months switch
    {
        < 1 => pt ? "este mês" : "this month",
        < 12 => pt ? $"há {months} meses" : $"{months} months ago",
        _ => pt ? $"há {months / 12} ano(s) e {months % 12} mes(es)" : $"{months / 12} year(s), {months % 12} month(s) ago",
    };
}

/// <summary>Internet tools above the network tweaks: latency test and DNS cache flush. Read-only except the flush.</summary>
public sealed class InternetPanel : Border
{
    private readonly WrapPanel _results = new() { Margin = new Thickness(0, 12, 0, 0) };

    public InternetPanel()
    {
        Style = Ui.St("Panel");
        Margin = new Thickness(0, 0, 0, 14);
        var sp = new StackPanel();
        var top = new DockPanel();
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        DockPanel.SetDock(buttons, Dock.Right);
        buttons.Children.Add(Ui.Button(L.S("Test connection", "Testar conexão"), () => _ = TestAsync(), "Primary"));
        var flush = Ui.Button(L.S("Clear DNS cache", "Limpar cache de DNS"), Flush);
        flush.Margin = new Thickness(8, 0, 0, 0);
        flush.ToolTip = L.S("Fixes sites that do not open after a DNS change. Safe: Windows rebuilds the cache.", "Resolve sites que não abrem depois de mudar o DNS. Seguro: o Windows refaz o cache.");
        buttons.Children.Add(flush);
        top.Children.Add(buttons);
        var icon = Ui.IconBox("Network", "Accent", 40);
        top.Children.Add(icon);
        var t = new StackPanel { Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        t.Children.Add(new TextBlock { Text = L.S("Internet", "Internet"), Style = Ui.St("H2"), Margin = new Thickness(0) });
        t.Children.Add(Ui.Muted(L.S("Measure your latency (ping) and fix common connection problems.", "Meça sua latência (ping) e resolva problemas comuns de conexão.")));
        top.Children.Add(t);
        sp.Children.Add(top);
        sp.Children.Add(_results);
        Child = sp;
    }

    private async Task TestAsync()
    {
        _results.Children.Clear();
        var gateway = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up)
            .SelectMany(n => n.GetIPProperties().GatewayAddresses).Select(g => g.Address)
            .FirstOrDefault(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !a.Equals(System.Net.IPAddress.Any));
        var targets = new List<(string Name, string Host)>();
        if (gateway is not null) targets.Add((L.S("Your router", "Seu roteador"), gateway.ToString()));
        targets.Add(("Cloudflare DNS", "1.1.1.1"));
        targets.Add(("Google DNS", "8.8.8.8"));
        foreach (var (name, host) in targets)
        {
            var value = new TextBlock { Text = "…", Style = Ui.St("Stat"), FontSize = 26 };
            var cap = new TextBlock { Text = name, Style = Ui.St("MutedText"), FontSize = 12 };
            var tile = new StackPanel();
            tile.Children.Add(value);
            tile.Children.Add(cap);
            _results.Children.Add(new Border { Child = tile, Style = Ui.St("Card"), Width = 170, Margin = new Thickness(0, 0, 10, 0) });
            var times = new List<long>();
            using var ping = new System.Net.NetworkInformation.Ping();
            for (int i = 0; i < 4; i++)
            {
                try { var r = await ping.SendPingAsync(host, 1500); if (r.Status == System.Net.NetworkInformation.IPStatus.Success) times.Add(r.RoundtripTime); }
                catch (System.Net.NetworkInformation.PingException) { }
            }
            if (times.Count == 0) { value.Text = "—"; cap.Text = name + L.S(" · no reply", " · sem resposta"); continue; }
            var avg = times.Average();
            value.Text = $"{avg:0} ms";
            value.Foreground = Ui.Br(avg < 30 ? "Success" : avg < 80 ? "Warning" : "Danger");
            var jitter = times.Max() - times.Min();
            cap.Text = $"{name} · {L.S("variation", "variação")} {jitter} ms{(times.Count < 4 ? L.S($" · {4 - times.Count} lost", $" · {4 - times.Count} perdidos") : "")}";
        }
    }

    [System.Runtime.InteropServices.DllImport("dnsapi.dll")] private static extern bool DnsFlushResolverCache();

    private static void Flush()
    {
        var ok = DnsFlushResolverCache();
        AppState.Log("dns flush " + ok);
        Dialog.Info(L.S("DNS cache", "Cache de DNS"), ok ? L.S("DNS cache cleared.", "Cache de DNS limpo.") : L.S("Windows refused to clear the DNS cache.", "O Windows recusou limpar o cache de DNS."));
    }
}
