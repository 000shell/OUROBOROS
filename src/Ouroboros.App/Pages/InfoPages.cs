using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Ouroboros.App.Infrastructure;
using Ouroboros.Core.Detection;
using Ouroboros.Core.Platform;

namespace Ouroboros.App.Pages;

public sealed class DashboardPage : UserControl
{
    public DashboardPage(Action<string> navigate)
    {
        var hw = AppState.Hardware;
        var win = AppState.Windows;
        var (root, body, _) = Ui.Page("Dashboard", "This PC as OUROBOROS sees it, and what needs your attention.");

        var gpu = hw.Gpus.Count > 0 ? string.Join(" + ", hw.Gpus.Select(g => g.Name)) : "Not detected";
        body.Children.Add(Ui.Panel(Ui.KeyValues(
        [
            ("Windows", $"{win.ProductName} {win.DisplayVersion} (build {win.Build}.{win.Ubr})"),
            ("Installation", win.Verdict),
            ("Processor", hw.CpuName),
            ("Graphics", gpu),
            ("Motherboard", $"{hw.BoardVendor} {hw.BoardModel}"),
            ("Memory", $"{hw.RamBytes / 1073741824.0:0.#} GB"),
            ("Network", hw.WiredActive ? "Ethernet connected" : hw.WirelessActive ? "Wi-Fi connected" : "No active connection detected"),
        ])));

        body.Children.Add(Ui.H2("Status"));
        var engine = AppState.Engine;
        var reverted = engine.FindReverted();
        var items = new List<(string, string)>
        {
            ("Applied changes", engine.Applied.Count == 0 ? "None" : $"{engine.Applied.Count} (all reversible from the Restore Center)"),
            ("Reverted by Windows", reverted.Count == 0 ? "None" : string.Join(", ", reverted.Select(r => r.Name))),
            ("Administrator rights", Elevation.IsElevated ? "Yes" : "No. Reading works; changes ask to restart as administrator."),
            ("Snapshots", $"{AppState.Snapshots.List().Count} stored"),
        };
        body.Children.Add(Ui.Panel(Ui.KeyValues(items)));

        if (win.CustomizationSignals.Count > 0)
        {
            body.Children.Add(Ui.H2("Modified Windows"));
            body.Children.Add(Ui.Panel(Ui.KeyValues(win.CustomizationSignals.Select(s => ("Signal", s))
                .Concat(win.MissingComponents.Count > 0 ? [("Missing components", string.Join(", ", win.MissingComponents))] : [])
                .Concat(win.MissingServices.Count > 0 ? [("Missing standard services", string.Join(", ", win.MissingServices))] : []))));
        }

        var actions = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        foreach (var (label, page) in new[] { ("Review Windows settings", "Windows"), ("Clean up disk space", "Cleanup"), ("Startup programs", "Startup"), ("Restore Center", "Restore Center") })
        {
            var b = Ui.Button(label, () => navigate(page));
            b.Margin = new Thickness(0, 0, 8, 8);
            actions.Children.Add(b);
        }
        body.Children.Add(actions);
        Content = root;
    }
}

public sealed class HardwarePage : UserControl
{
    public HardwarePage()
    {
        var (root, body, toolbar) = Ui.Page("Hardware", "Detected with Windows Management Instrumentation and Windows APIs. Serial numbers, MAC addresses and IDs are never read.");
        toolbar.Children.Add(Ui.Button("Copy report", () =>
        {
            var text = string.Join("\n\n", AppState.Hardware.Sections.Select(s => s.Title + "\n" + string.Join("\n", s.Items.Select(i => $"  {i.Label}: {i.Value}"))));
            Clipboard.SetText(text);
        }));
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
        Content = root;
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

        body.Children.Add(Ui.H2("Data"));
        body.Children.Add(Ui.Panel(Ui.KeyValues(
        [
            ("App data folder", AppState.Store.Root),
            ("Contents", "applied.json (changes and their original values), snapshots, journal, history.jsonl, logs, settings.json"),
            ("Network use", "None. OUROBOROS works offline and sends no telemetry."),
        ])));
        body.Children.Add(Ui.Button("Open app data folder", () => Process.Start(new ProcessStartInfo(AppState.Store.Root) { UseShellExecute = true })));

        body.Children.Add(Ui.H2("About"));
        body.Children.Add(Ui.Muted($"OUROBOROS {AppState.Version} · MIT License · Windows 10 and 11, x64"));
        Content = root;
    }
}

public sealed class DocsPage : UserControl
{
    public DocsPage()
    {
        var (root, body, _) = Ui.Page("Documentation", "Guides installed with OUROBOROS. They open in your default Markdown or text viewer.");
        var dir = Path.Combine(AppContext.BaseDirectory, "docs");
        if (!Directory.Exists(dir))
        {
            body.Children.Add(Ui.Muted("The documentation folder was not found next to OUROBOROS.exe. It is also available in the GitHub repository."));
        }
        else
        {
            foreach (var f in Directory.EnumerateFiles(dir, "*.md").Order())
            {
                var file = f;
                var b = Ui.Button(Path.GetFileNameWithoutExtension(f).Replace('_', ' '), () =>
                {
                    try { Process.Start(new ProcessStartInfo(file) { UseShellExecute = true }); }
                    catch { Process.Start(new ProcessStartInfo("notepad.exe", $"\"{file}\"") { UseShellExecute = true }); }
                });
                b.HorizontalAlignment = HorizontalAlignment.Left;
                b.Margin = new Thickness(0, 0, 0, 8);
                body.Children.Add(b);
            }
        }
        body.Children.Add(Ui.H2("Principles"));
        body.Children.Add(Ui.Muted(
            "• Every change is individual, explained and reversible.\n" +
            "• A tweak is never called \"Performance verified\" without repeatable lab measurements.\n" +
            "• Security features are never weakened automatically.\n" +
            "• OUROBOROS never loads drivers, never touches game memory and never injects into games."));
        Content = root;
    }
}
