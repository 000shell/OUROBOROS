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
    internal static readonly (int Level, string En, string Pt, string EnDesc, string PtDesc)[] Presets =
    [
        (Optimizer.Basic, "Basic", "Básico", "Privacy, cleaner Windows, mouse and display.", "Privacidade, Windows mais limpo, mouse e tela."),
        (Optimizer.Balanced, "Balanced", "Equilibrado", "Basic, plus game and driver settings.", "Básico, mais ajustes de jogos e drivers."),
        (Optimizer.Extreme, "Extreme", "Extremo", "Includes experimental changes. Test your games afterwards.", "Inclui ajustes experimentais. Teste os jogos depois."),
    ];

    private readonly StackPanel _body;
    private readonly Action<string> _navigate;
    private int _score;

    public DashboardPage(Action<string> navigate)
    {
        _navigate = navigate;
        var (root, body, _) = Ui.Page("Dashboard", "");
        _body = body;
        Content = root;
        Changes.Changed += Render;
        Unloaded += (_, _) => Changes.Changed -= Render;
        Render();
    }

    /// <summary>Rebuilt after every change: the score, the presets and the counts all depend on what is applied.</summary>
    private void Render()
    {
        _body.Children.Clear();
        var items = Optimizer.Items();
        var score = Optimizer.Score(items);
        var pending = Optimizer.Pending(items, Optimizer.Balanced);

        var hero = new StackPanel { Orientation = Orientation.Horizontal };
        hero.Children.Add(Ui.Ring(score, 128, "Accent", _score));
        _score = score;
        var head = new StackPanel { Margin = new Thickness(24, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        head.Children.Add(new TextBlock
        {
            Text = pending.Count == 0 ? L.S("Everything recommended is in place", "Tudo o que é recomendado está ativo")
                : pending.Count == 1 ? L.S("1 recommended change for this PC", "1 ajuste recomendado para este computador")
                : L.S($"{pending.Count} recommended changes for this PC", $"{pending.Count} ajustes recomendados para este computador"),
            Style = Ui.St("H1"), FontSize = 20
        });
        head.Children.Add(new TextBlock { Text = L.S("Every change can be reverted.", "Toda alteração pode ser revertida."), Style = Ui.St("MutedText"), FontSize = 13, Margin = new Thickness(0, 4, 0, 0) });
        if (pending.Count > 0)
        {
            var go = Ui.Button(L.S("Apply recommended", "Aplicar recomendados"), () => Changes.Apply(pending.Select(i => i.Tweak.Id).ToList()), "Primary");
            go.Margin = new Thickness(0, 12, 0, 0);
            go.Padding = new Thickness(20, 8, 20, 9);
            head.Children.Add(go);
        }
        hero.Children.Add(head);
        _body.Children.Add(new Border { Child = hero, Style = Ui.St("Panel"), Padding = new Thickness(20, 16, 20, 16) });

        var presets = new UniformGrid { Columns = 3, Margin = new Thickness(0, 10, -10, 0) };
        foreach (var p in Presets)
        {
            var todo = Optimizer.Pending(items, p.Level);
            var card = new DockPanel();
            var btn = Ui.Button(todo.Count == 0 ? L.S("Applied", "Aplicado") : L.S($"Apply ({todo.Count})", $"Aplicar ({todo.Count})"), () => Changes.Apply(todo.Select(i => i.Tweak.Id).ToList()), p.Level == Optimizer.Balanced ? "Primary" : null);
            btn.IsEnabled = todo.Count > 0;
            btn.MinWidth = 100;
            DockPanel.SetDock(btn, Dock.Bottom);
            card.Children.Add(btn);
            var text = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            text.Children.Add(new TextBlock { Text = L.S(p.En, p.Pt), FontSize = 15.5, FontWeight = FontWeights.SemiBold });
            text.Children.Add(new TextBlock { Text = L.S(p.EnDesc, p.PtDesc), Style = Ui.St("MutedText"), FontSize = 12.5, Margin = new Thickness(0, 3, 0, 0) });
            card.Children.Add(text);
            presets.Children.Add(new Border { Child = card, Style = Ui.St("Card"), Padding = new Thickness(16, 14, 16, 14), Margin = new Thickness(0, 0, 10, 0) });
        }
        _body.Children.Add(presets);

        var tiles = new UniformGrid { Columns = 4, Margin = new Thickness(0, 10, -10, 0) };
        var junk = Ui.Tile("Cleanup", "Muted", "…", L.S("unneeded files", "arquivos desnecessários"), () => _navigate("Cleanup"));
        var drivers = Ui.Tile("Drivers", "Muted", "…", "drivers", () => _navigate("Drivers"));
        tiles.Children.Add(junk);
        tiles.Children.Add(drivers);
        tiles.Children.Add(Ui.Tile("Restore Center", "Muted", AppState.Engine.Undoable.Count.ToString(), L.S("changes applied", "alterações aplicadas"), () => _navigate("Restore Center")));
        tiles.Children.Add(Ui.Tile("Hardware", "Muted", $"{AppState.Hardware.RamBytes / 1073741824.0:0} GB", L.S("of memory", "de memória"), () => _navigate("Hardware")));
        _body.Children.Add(tiles);
        _ = FillAsync(junk, drivers);
    }

    private static async Task FillAsync(Border junk, Border drivers)
    {
        try
        {
            var r = await JunkScanner.Results;
            ((TextBlock)junk.Tag).Text = JunkScanner.Size(JunkScanner.JunkBytes(r));
            var old = (await DriverScanner.Results).Count(x => x.Status > 0);
            ((TextBlock)drivers.Tag).Text = old == 0 ? L.S("Up to date", "Em dia") : L.S($"{old} to check", $"{old} a verificar");
        }
        catch (Exception e) { AppState.Log("dashboard fill: " + e.Message); }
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

        body.Children.Add(Ui.H2(L.S("Appearance", "Aparência")));
        var motion = new CheckBox { Content = L.S("Animations and smooth scrolling", "Animações e rolagem suave"), IsChecked = s.Animations, Margin = new Thickness(0, 4, 0, 8) };
        motion.Click += (_, _) => { s.Animations = motion.IsChecked == true; AppState.SaveSettings(); };
        body.Children.Add(motion);
        var tray = new CheckBox { Content = L.S("Keep an icon next to the clock when the window is closed", "Manter um ícone perto do relógio ao fechar a janela"), IsChecked = s.TrayIcon, Margin = new Thickness(0, 4, 0, 8) };
        tray.Click += (_, _) => { s.TrayIcon = tray.IsChecked == true; AppState.SaveSettings(); ((MainWindow)Application.Current.MainWindow).UpdateTray(); };
        body.Children.Add(tray);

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
            ("Network use", "Only when you start a test on the Network page (your router, Cloudflare, Google, Quad9 and Valve's game servers) or open a link. OUROBOROS sends no telemetry and has no account."),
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
