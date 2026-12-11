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
            "Choose what to clean. Scan first: you see every file before anything is deleted, and you can exclude files or folders. Locked files are skipped; no program is closed.");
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
    }

    private IEnumerable<CleanupCategory> AllCategories => CleanupEngine.Categories.Concat(CustomFolders.Select(CleanupEngine.Custom));

    private static string Size(long b) => b >= 1L << 30 ? $"{b / (double)(1L << 30):0.00} GB" : b >= 1 << 20 ? $"{b / (double)(1 << 20):0.0} MB" : $"{b / 1024.0:0} KB";

    private void Render()
    {
        _body.Children.Clear();
        var present = AllCategories.Where(c => c.IsRecycleBin || CleanupEngine.ResolveRoots(c).Any()).ToList();
        foreach (var c in present) _body.Children.Add(Row(c));
        var absent = AllCategories.Count() - present.Count;
        if (absent > 0) _body.Children.Add(new TextBlock { Text = $"{absent} categor{(absent == 1 ? "y" : "ies")} hidden because the folders do not exist on this PC (for example caches of graphics drivers that are not installed).", Style = Ui.St("MutedText"), Margin = new Thickness(0, 12, 0, 0) });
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
        var pick = new CheckBox { Content = new TextBlock { Text = c.Name, FontWeight = FontWeights.SemiBold }, IsChecked = _picked.Contains(c.Id) };
        pick.Click += (_, _) => { if (pick.IsChecked == true) _picked.Add(c.Id); else _picked.Remove(c.Id); Render(); };
        if (c.RequiresAdmin && !Elevation.IsElevated) pick.ToolTip = "Needs administrator rights to scan fully.";
        head.Children.Add(pick);
        if (_scans.TryGetValue(c.Id, out var scan))
        {
            var size = c.IsRecycleBin ? $"{Size(scan.RecycleBinBytes)} in {scan.RecycleBinItems} item(s)"
                : $"{Size(scan.Files.Where(f => !IsExcluded(f.Path)).Sum(f => f.Size))} in {scan.Files.Count(f => !IsExcluded(f.Path))} file(s)";
            head.Children.Add(new TextBlock { Text = size, Foreground = Ui.Br("Accent"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center });
        }
        panel.Children.Add(head);

        var badges = new WrapPanel { Margin = new Thickness(24, 4, 0, 0) };
        if (c.MayCauseStutter) badges.Children.Add(Ui.Badge("May cause stutter once", "Warning", "Caches are rebuilt while you play."));
        if (c.PermanentLoss) badges.Children.Add(Ui.Badge("Permanent", "Danger", "Deleted data cannot be recovered."));
        badges.Children.Add(Ui.Badge(c.Recreated ? "Recreated automatically" : "Not recreated", "Muted"));
        if (c.RequiresAdmin) badges.Children.Add(Ui.Badge("Admin", "Muted"));
        panel.Children.Add(badges);

        var details = Ui.KeyValues(
        [
            ("Contains", c.Contains),
            ("Location", c.IsRecycleBin ? "Recycle Bin on every drive" : string.Join("\n", c.Roots)),
            ("Why it exists", c.WhyItExists),
            ("After deletion", c.AfterDeletion),
        ], 140);
        details.Margin = new Thickness(24, 6, 0, 0);
        details.Visibility = Visibility.Collapsed;
        panel.Children.Add(details);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(18, 4, 0, 0) };
        buttons.Children.Add(Ui.Button("Info", () => details.Visibility = details.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible, "Ghost"));
        if (scan is not null && !c.IsRecycleBin && scan.Files.Count > 0)
            buttons.Children.Add(Ui.Button($"Inspect files ({scan.Files.Count})", () => Inspect(scan), "Ghost"));
        if (c.Id.StartsWith("custom:"))
            buttons.Children.Add(Ui.Button("Remove folder", () => { CustomFolders.Remove(c.Roots[0]); _picked.Remove(c.Id); _scans.Remove(c.Id); Render(); }, "Ghost"));
        if (scan?.Errors.Count > 0) buttons.Children.Add(new TextBlock { Text = string.Join("; ", scan.Errors), Style = Ui.St("MutedText"), Foreground = Ui.Br("Warning"), VerticalAlignment = VerticalAlignment.Center });
        panel.Children.Add(buttons);
        return new Border { Child = panel, BorderBrush = Ui.Br("Line"), BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(0, 10, 0, 10) };
    }

    private async void Scan()
    {
        var cats = AllCategories.Where(c => _picked.Contains(c.Id)).ToList();
        if (cats.Count == 0) { Dialog.Info("Nothing selected", "Tick the categories you want to scan."); return; }
        _scanBtn.IsEnabled = false;
        _summary.Text = "Scanning…";
        foreach (var c in cats) _scans[c.Id] = await Task.Run(() => CleanupEngine.Scan(c));
        _scanBtn.IsEnabled = true;
        Render();
    }

    private void Inspect(ScanResult scan)
    {
        var win = new Window
        {
            Title = $"Files: {scan.Category.Name}", Width = 900, Height = 600, Background = Ui.Br("Surface"),
            Owner = Window.GetWindow(this), WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        var list = new ListBox { Style = Ui.St("Rows") };
        var items = scan.Files.OrderByDescending(f => f.Size).Select(f =>
        {
            var cb = new CheckBox { IsChecked = !IsExcluded(f.Path), ToolTip = "Untick to keep this file", Tag = f.Path };
            cb.Content = new TextBlock { Text = $"{Size(f.Size),10}   {f.Modified:yyyy-MM-dd}   {f.Path}", FontFamily = (System.Windows.Media.FontFamily)Application.Current.Resources["MonoFont"], FontSize = 12 };
            cb.Click += (_, _) => { if (cb.IsChecked == true) _excluded.Remove(f.Path); else _excluded.Add(f.Path); };
            return cb;
        }).ToList();
        list.ItemsSource = items;
        var dock = new DockPanel { Margin = new Thickness(12) };
        var top = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        top.Children.Add(Ui.Muted("Untick files to keep them. Folder exclusions: "));
        var folder = new TextBox { Width = 380, ToolTip = "Folder path to exclude (and everything inside it)" };
        top.Children.Add(folder);
        var add = Ui.Button("Exclude folder", () =>
        {
            var p = folder.Text.Trim();
            if (p.Length == 0) return;
            _excluded.Add(p.TrimEnd('\\'));
            foreach (var cb in items) cb.IsChecked = !IsExcluded((string)cb.Tag);
            folder.Clear();
        });
        add.Margin = new Thickness(6, 0, 0, 0);
        top.Children.Add(add);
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
        var lines = scans.Select(s => $"• {s.Category.Name}: {(s.Category.IsRecycleBin ? Size(s.RecycleBinBytes) : $"{s.Files.Count(f => !IsExcluded(f.Path))} files")}" +
                                      (s.Category.PermanentLoss ? "  (permanent)" : ""));
        if (!Dialog.Confirm("Delete previewed files?", "Only the files shown in the previews are deleted:\n\n" + string.Join("\n", lines) +
                "\n\nDeleted files do not go to the Recycle Bin.", "Delete", danger: scans.Any(s => s.Category.PermanentLoss)))
            return;
        _cleanBtn.IsEnabled = false;
        _summary.Text = "Deleting…";
        var excluded = new HashSet<string>(_excluded, StringComparer.OrdinalIgnoreCase);
        var results = await Task.Run(() => scans.Select(s => (s.Category.Name, R: CleanupEngine.Delete(s, excluded))).ToList());
        foreach (var s in scans) _scans.Remove(s.Category.Id);
        AppState.Store.AppendHistory("cleanup", string.Join(", ", results.Select(r => r.Name)), $"{Size(results.Sum(r => r.R.FreedBytes))} freed");
        Dialog.Info("Cleanup finished", string.Join("\n", results.Select(r =>
            $"• {r.Name}: {r.R.Deleted} deleted, {Size(r.R.FreedBytes)} freed" +
            (r.R.SkippedLocked > 0 ? $", {r.R.SkippedLocked} in use (skipped)" : "") +
            (r.R.SkippedExcluded > 0 ? $", {r.R.SkippedExcluded} excluded" : "") +
            (r.R.Errors.Count > 0 ? $"\n   {string.Join("\n   ", r.R.Errors)}" : ""))));
        Render();
    }
}
