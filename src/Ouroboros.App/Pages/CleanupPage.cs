using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Ouroboros.App.Infrastructure;
using Ouroboros.Core.Cleanup;
using Ouroboros.Core.Platform;

namespace Ouroboros.App.Pages;

public sealed class CleanupPage : UserControl
{
    private static readonly List<string> CustomFolders = [];
    private readonly StackPanel _body;
    private readonly Dictionary<string, ScanResult> _scans = [];
    private readonly HashSet<string> _picked = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _excluded = new(StringComparer.OrdinalIgnoreCase);
    private readonly Button _scanBtn, _cleanBtn;
    private readonly TextBlock _summary = new() { Style = Ui.St("MutedText"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 0, 0) };

    public CleanupPage()
    {
        var (root, body, toolbar) = Ui.Page("Cleanup",
            "Scan first, review every file, then delete.");
        _body = body;
        _scanBtn = Ui.Button("Scan selected", Scan);
        _cleanBtn = Ui.Button("Delete previewed files", Clean, "Primary");
        _cleanBtn.Margin = new Thickness(8, 0, 0, 0);
        _cleanBtn.IsEnabled = false;
        var add = Ui.Button("Add custom folder", AddFolder);
        add.Margin = new Thickness(8, 0, 0, 0);
        toolbar.Children.Add(_scanBtn);
        toolbar.Children.Add(_cleanBtn);
        toolbar.Children.Add(add);
        toolbar.Children.Add(_summary);
        Content = root;
        Render();
        _ = AutoScanAsync();
    }

    private bool _autoScanning = true;

    /// <summary>Read-only scan of every category as soon as the page opens, so the user sees the sizes at once.</summary>
    private async Task AutoScanAsync(bool pick = true)
    {
        try
        {
            var r = await JunkScanner.Results;
            foreach (var (id, scan) in r)
            {
                _scans.TryAdd(id, scan);
                if (pick && JunkScanner.IsJunk(scan.Category) && scan.TotalBytes > 0) _picked.Add(id);
            }
        }
        catch (Exception e) { AppState.Log("cleanup auto scan: " + e.Message); }
        _autoScanning = false;
        Render();
    }

    /// <summary>Big number at the top: how much can be freed.</summary>
    private UIElement Hero()
    {
        var junk = _scans.Values.Where(s => JunkScanner.IsJunk(s.Category)).Sum(s => s.TotalBytes);
        var row = new DockPanel();
        row.Children.Add(Ui.Spot("Cleanup", 60));
        var t = new StackPanel { Margin = new Thickness(18, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        t.Children.Add(new TextBlock { Text = L.S("Junk files found", "Arquivos inúteis encontrados"), Style = Ui.St("Label"), FontSize = 11.5 });
        t.Children.Add(new TextBlock { Text = _autoScanning ? L.S("Scanning…", "Analisando…") : JunkScanner.Size(junk), Style = Ui.St("Stat"), FontSize = 38, Foreground = Ui.Br(junk > 1L << 30 ? "Warning" : "Text") });
        t.Children.Add(Ui.Muted(_autoScanning ? L.S("Measuring temporary files and caches. Nothing is deleted.", "Medindo arquivos temporários e caches. Nada é apagado.")
            : L.S("Temporary files and caches you can delete safely. Review below, then press Delete.", "Arquivos temporários e caches que você pode apagar com segurança. Revise abaixo e clique em Excluir.")));
        row.Children.Add(t);
        return new Border { Child = row, Style = Ui.St("Panel"), Padding = new Thickness(22), Margin = new Thickness(0, 0, 0, 14) };
    }

    private IEnumerable<CleanupCategory> AllCategories => CleanupEngine.Categories.Concat(CustomFolders.Select(CleanupEngine.Custom));

    private static string Size(long b) => b >= 1L << 30 ? $"{b / (double)(1L << 30):0.00} GB" : b >= 1 << 20 ? $"{b / (double)(1 << 20):0.0} MB" : $"{b / 1024.0:0} KB";

    private void Render()
    {
        _body.Children.Clear();
        _body.Children.Add(Hero());
        var present = AllCategories.Where(c => c.IsRecycleBin || CleanupEngine.ResolveRoots(c).Any()).ToList();
        foreach (var c in present) _body.Children.Add(Row(c));
        var absent = AllCategories.Count() - present.Count;
        if (absent > 0) _body.Children.Add(new TextBlock { Text = $"{absent} categor{(absent == 1 ? "y" : "ies")} hidden (not on this PC).", Style = Ui.St("MutedText"), Margin = new Thickness(0, 12, 0, 0) });
        UpdateSummary();
    }

    /// <summary>Totals and button state only: ticking a box must not rebuild the list.</summary>
    private void UpdateSummary()
    {
        var total = _scans.Where(s => _picked.Contains(s.Key)).Sum(s => s.Value.Category.IsRecycleBin ? s.Value.RecycleBinBytes
            : s.Value.Files.Where(f => !IsExcluded(f.Path)).Sum(f => f.Size));
        _summary.Text = _scans.Count == 0 ? "Nothing scanned yet." : $"Previewed for deletion: {Size(total)}";
        _cleanBtn.IsEnabled = _scans.Keys.Any(_picked.Contains);
    }

    private bool IsExcluded(string path) => _excluded.Any(x => string.Equals(path, x, StringComparison.OrdinalIgnoreCase) || CleanupEngine.IsInside(path, x));

    private UIElement Row(CleanupCategory c)
    {
        var panel = new StackPanel();
        var head = new DockPanel();
        var pick = new CheckBox { Content = new TextBlock { Text = c.Name, FontWeight = FontWeights.Bold, FontSize = 14 }, IsChecked = _picked.Contains(c.Id), VerticalAlignment = VerticalAlignment.Center };
        pick.Click += (_, _) => { if (pick.IsChecked == true) _picked.Add(c.Id); else _picked.Remove(c.Id); UpdateSummary(); };
        if (c.RequiresAdmin && !Elevation.IsElevated) pick.ToolTip = "Needs administrator rights to scan fully.";
        // One line: checkbox on the left; result and actions on the right.
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(buttons, Dock.Right);
        head.Children.Add(buttons);
        var icon = Ui.IconBox(c.Id.StartsWith("custom:") ? "Cleanup" : c.Id, c.PermanentLoss ? "Danger" : c.MayCauseStutter ? "Warning" : "Accent", 34);
        icon.Margin = new Thickness(0, 0, 12, 0);
        icon.VerticalAlignment = VerticalAlignment.Center;
        head.Children.Add(icon);
        head.Children.Add(pick);
        _scans.TryGetValue(c.Id, out var scan);
        if (scan is not null)
        {
            var size = c.IsRecycleBin ? $"{Size(scan.RecycleBinBytes)} in {scan.RecycleBinItems} item(s)"
                : $"{Size(scan.Files.Where(f => !IsExcluded(f.Path)).Sum(f => f.Size))} in {scan.Files.Count(f => !IsExcluded(f.Path))} file(s)";
            buttons.Children.Add(new TextBlock { Text = size, Foreground = Ui.Br("AccentHover"), FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        }
        panel.Children.Add(head);

        var badges = new WrapPanel { Margin = new Thickness(46, 6, 0, 0) };
        if (c.MayCauseStutter) badges.Children.Add(Ui.Badge("May cause stutter once", "Warning", "Caches are rebuilt while you play."));
        if (c.PermanentLoss) badges.Children.Add(Ui.Badge("Permanent", "Danger", "Deleted data cannot be recovered."));
        if (badges.Children.Count > 0) panel.Children.Add(badges);

        var details = Ui.KeyValues(
        [
            ("Contains", c.Contains),
            ("Location", c.IsRecycleBin ? "Recycle Bin on every drive" : string.Join("\n", c.Roots)),
            ("Why it exists", c.WhyItExists),
            ("After deletion", c.AfterDeletion),
            ("Recreated", c.Recreated ? "Yes, automatically" : "No"),
            ("Administrator rights", c.RequiresAdmin ? "Required" : "Not required"),
        ], 140);
        details.Margin = new Thickness(27, 8, 0, 0);
        details.Visibility = Visibility.Collapsed;
        panel.Children.Add(details);

        buttons.Children.Add(Ui.Button("Info", () => Ui.Toggle(details), "Ghost"));
        if (scan is not null && !c.IsRecycleBin && scan.Files.Count > 0)
            buttons.Children.Add(Ui.Button($"Inspect files ({scan.Files.Count})", () => Inspect(scan), "Ghost"));
        if (c.Id.StartsWith("custom:"))
            buttons.Children.Add(Ui.Button("Remove folder", () => { CustomFolders.Remove(c.Roots[0]); _picked.Remove(c.Id); _scans.Remove(c.Id); Render(); }, "Ghost"));
        if (scan?.Errors.Count > 0) panel.Children.Add(new TextBlock { Text = string.Join("; ", scan.Errors), Style = Ui.St("MutedText"), Foreground = Ui.Br("Warning"), Margin = new Thickness(27, 6, 0, 0) });
        return new Border { Child = panel, Style = Ui.St("Card") };
    }

    private async void Scan()
    {
        var cats = AllCategories.Where(c => _picked.Contains(c.Id)).ToList();
        if (cats.Count == 0) { Dialog.Info("Nothing selected", "Tick the categories you want to scan."); return; }
        _scanBtn.IsEnabled = false;
        _summary.Text = "Scanning…";
        try
        {
            foreach (var c in cats) JunkScanner.Update(_scans[c.Id] = await Task.Run(() => CleanupEngine.Scan(c)));
            Changes.NotifyChanged();
        }
        catch (Exception e) { AppState.Log("cleanup scan: " + e); Dialog.Info("Unexpected error", e.Message); }
        _scanBtn.IsEnabled = true;
        Render();
    }

    private void Inspect(ScanResult scan)
    {
        var win = Ui.Sheet($"{L.S("Files", "Arquivos")}: {L.T(scan.Category.Name)}", 960, 620, this);
        var list = new ListBox { Style = Ui.St("Rows") };
        var items = scan.Files.OrderByDescending(f => f.Size).Select(f =>
        {
            var cb = new CheckBox { IsChecked = !IsExcluded(f.Path), ToolTip = L.S("Untick to keep this file", "Desmarque para manter este arquivo"), Tag = f.Path };
            cb.Content = new TextBlock { Text = $"{Size(f.Size),10}   {f.Modified.ToString("d", L.Culture)}   {f.Path}", FontFamily = (System.Windows.Media.FontFamily)Application.Current.Resources["MonoFont"], FontSize = 12 };
            cb.Click += (_, _) => { if (cb.IsChecked == true) _excluded.Remove(f.Path); else _excluded.Add(f.Path); };
            return cb;
        }).ToList();
        list.ItemsSource = items;
        var dock = new DockPanel { Margin = new Thickness(12) };
        var top = new DockPanel { Margin = new Thickness(4, 4, 4, 12), LastChildFill = true };
        var hint = Ui.Muted(L.S("Untick files to keep them. Exclude a whole folder:", "Desmarque os arquivos que quiser manter. Excluir uma pasta inteira:"));
        hint.VerticalAlignment = VerticalAlignment.Center;
        hint.Margin = new Thickness(0, 0, 10, 0);
        DockPanel.SetDock(hint, Dock.Left);
        top.Children.Add(hint);
        var folder = new TextBox { ToolTip = "Folder path to exclude (and everything inside it)", VerticalAlignment = VerticalAlignment.Center };
        var add = Ui.Button("Exclude folder", () =>
        {
            var p = folder.Text.Trim();
            if (p.Length == 0) return;
            _excluded.Add(p.TrimEnd('\\'));
            foreach (var cb in items) cb.IsChecked = !IsExcluded((string)cb.Tag);
            folder.Clear();
        });
        add.Margin = new Thickness(8, 0, 0, 0);
        DockPanel.SetDock(add, Dock.Right);
        top.Children.Add(add);
        top.Children.Add(folder);
        DockPanel.SetDock(top, Dock.Top);
        dock.Children.Add(top);
        dock.Children.Add(list);
        win.Content = dock;
        win.ShowDialog();
        Render();
    }

    private void AddFolder()
    {
        var dlg = new OpenFolderDialog { Title = "Choose a folder to clean" };
        if (dlg.ShowDialog() != true) return;
        if (CleanupEngine.CustomFolderProblem(dlg.FolderName) is { } problem) { Dialog.Info("Folder not allowed", problem); return; }
        if (!CustomFolders.Contains(dlg.FolderName, StringComparer.OrdinalIgnoreCase)) CustomFolders.Add(dlg.FolderName);
        Render();
    }

    private async void Clean()
    {
        var scans = _scans.Where(s => _picked.Contains(s.Key)).Select(s => s.Value).ToList();
        if (scans.Count == 0) return;
        var lines = scans.Select(s => $"• {L.T(s.Category.Name)}: {(s.Category.IsRecycleBin ? Size(s.RecycleBinBytes) : $"{s.Files.Count(f => !IsExcluded(f.Path))} {L.S("files", "arquivos")}")}" +
                                      (s.Category.PermanentLoss ? L.S("  (permanent)", "  (permanente)") : ""));
        if (!Dialog.Confirm("Delete previewed files?", "Only the files shown in the previews are deleted:\n\n" + string.Join("\n", lines) +
                "\n\nDeleted files do not go to the Recycle Bin.", "Delete", danger: scans.Any(s => s.Category.PermanentLoss)))
            return;
        _cleanBtn.IsEnabled = false;
        _summary.Text = "Deleting…";
        var excluded = new HashSet<string>(_excluded, StringComparer.OrdinalIgnoreCase);
        List<(string Name, DeleteResult R)> results;
        try { results = await Task.Run(() => scans.Select(s => (s.Category.Name, R: CleanupEngine.Delete(s, excluded))).ToList()); }
        catch (Exception e) { AppState.Log("cleanup: " + e); Dialog.Info("Unexpected error", e.Message); Render(); return; }
        foreach (var s in scans) _scans.Remove(s.Category.Id);
        JunkScanner.Invalidate();
        Changes.NotifyChanged();
        AppState.Store.AppendHistory("cleanup", string.Join(", ", results.Select(r => r.Name)), $"{Size(results.Sum(r => r.R.FreedBytes))} freed");
        Dialog.Info("Cleanup finished", string.Join("\n", results.Select(r =>
            $"• {r.Name}: {r.R.Deleted} deleted, {Size(r.R.FreedBytes)} freed" +
            (r.R.SkippedLocked > 0 ? $", {r.R.SkippedLocked} in use (skipped)" : "") +
            (r.R.SkippedExcluded > 0 ? $", {r.R.SkippedExcluded} excluded" : "") +
            (r.R.Errors.Count > 0 ? $"\n   {string.Join("\n   ", r.R.Errors)}" : ""))));
        // Files in use were skipped: measure again instead of showing zero. The user's ticks stay as they are.
        _autoScanning = true;
        Render();
        await AutoScanAsync(pick: false);
    }
}
