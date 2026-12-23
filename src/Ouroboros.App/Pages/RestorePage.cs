using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Ouroboros.App.Infrastructure;
using Ouroboros.Core.Engine;
using Ouroboros.Core.Platform;

namespace Ouroboros.App.Pages;

public sealed class RestorePage : UserControl
{
    private readonly StackPanel _body;
    private readonly HashSet<string> _picked = new(StringComparer.OrdinalIgnoreCase);

    public RestorePage()
    {
        var (root, body, _) = Ui.Page("Restore Center",
            "Undo one change, a group, or everything OUROBOROS did.");
        _body = body;
        Content = root;
        Changes.Changed += Render;
        Unloaded += (_, _) => Changes.Changed -= Render;
        Render();
    }

    private void Render()
    {
        _body.Children.Clear();
        var engine = AppState.Engine;
        var undoable = engine.Undoable;   // what was already like this before OUROBOROS has nothing to restore
        _picked.IntersectWith(undoable.Select(a => a.Id));   // a restored change must not stay ticked for the next time it is applied
        var reverted = engine.FindReverted().Select(t => t.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

        _body.Children.Add(Ui.H2($"Applied changes ({undoable.Count})"));
        if (undoable.Count == 0) _body.Children.Add(Ui.Muted("Nothing applied. Your system has none of OUROBOROS's changes."));
        else
        {
            var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            bar.Children.Add(Ui.Button("Restore selected", () => { if (_picked.Count > 0) Changes.Restore(_picked.ToList()); }));
            var all = Ui.Button("Restore everything", () =>
            {
                if (Dialog.Confirm("Restore everything?", $"All {undoable.Count} changes are undone, newest first, using the original values recorded before each change.", "Restore everything"))
                    Changes.Restore(undoable.Select(a => a.Id).ToList());
            }, "DangerButton");
            all.Margin = new Thickness(8, 0, 0, 0);
            bar.Children.Add(all);
            _body.Children.Add(bar);
            foreach (var a in undoable.OrderByDescending(a => a.AppliedAtUtc))
            {
                var t = engine.TryGet(a.Id);
                var g = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
                var cb = new CheckBox
                {
                    Content = new TextBlock { Text = $"{t?.Name ?? a.Id}", FontWeight = FontWeights.SemiBold },
                    IsChecked = _picked.Contains(a.Id), VerticalAlignment = VerticalAlignment.Center
                };
                cb.Click += (_, _) => { if (cb.IsChecked == true) _picked.Add(a.Id); else _picked.Remove(a.Id); };
                var right = new StackPanel { Orientation = Orientation.Horizontal };
                right.Children.Add(new TextBlock { Text = $"{a.AppliedAtUtc.ToLocalTime().ToString("g", L.Culture)} · {L.T(t?.Category ?? "")}", Style = Ui.St("MutedText"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
                if (reverted.Contains(a.Id))
                {
                    right.Children.Add(Ui.Badge("Reverted by Windows", "Warning", "The setting no longer has the value OUROBOROS applied, for example after a Windows update."));
                    var re = Ui.Button("Reapply", () =>
                    {
                        if (!Changes.EnsureAdmin(t?.RequiresAdmin ?? true)) return;
                        try { engine.Reapply(a.Id); } catch (Exception e) { Dialog.Info("Reapply failed", e.Message); }
                        Changes.NotifyChanged();
                    });
                    re.Margin = new Thickness(0, 0, 6, 0);
                    right.Children.Add(re);
                }
                if (engine.NeedsUpdate(a.Id))
                {
                    var up = Ui.Button(L.S("Update", "Atualizar"), () => Changes.Update(a.Id));
                    up.Margin = new Thickness(0, 0, 6, 0);
                    right.Children.Add(up);
                }
                right.Children.Add(Ui.Button("Restore", () => Changes.Restore([a.Id])));
                DockPanel.SetDock(right, Dock.Right);
                g.Children.Add(right);
                g.Children.Add(cb);
                var originals = string.Join("\n", a.Originals.Select(o => $"{o.Target} = {(o.Existed ? o.Data : L.S("(not set)", "(não definido)"))}"));
                g.ToolTip = L.S("Recorded originals:", "Valores originais guardados:") + "\n" + originals;
                _body.Children.Add(new Border { Child = g, BorderBrush = Ui.Br("Line"), BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(0, 4, 0, 4) });
            }
        }

        _body.Children.Add(Ui.H2("Snapshots"));
        _body.Children.Add(Ui.Muted("A snapshot records every setting OUROBOROS can change plus the start type of every service. Compare it with the current state and restore any value."));
        var sbar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 8) };
        sbar.Children.Add(Ui.Button("Take snapshot now", () =>
        {
            AppState.Snapshots.Capture($"Manual snapshot {DateTime.Now:yyyy-MM-dd HH:mm}", AppState.Database, Changes.AllServiceNames());
            Render();
        }));
        var imp = Ui.Button("Import…", () =>
        {
            var dlg = new OpenFileDialog { Filter = "OUROBOROS snapshot (*.json)|*.json" };
            if (dlg.ShowDialog() != true) return;
            try { AppState.Snapshots.Import(dlg.FileName, AppState.Engine.All.SelectMany(t => t.Actions).Select(a => a.Target)); Render(); }
            catch (Exception e) { Dialog.Info("Import failed", e.Message); }
        });
        imp.Margin = new Thickness(8, 0, 0, 0);
        sbar.Children.Add(imp);
        _body.Children.Add(sbar);
        foreach (var s in AppState.Snapshots.List().Take(30))
        {
            var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
            var btns = new StackPanel { Orientation = Orientation.Horizontal };
            btns.Children.Add(Ui.Button("Compare / restore", () => Compare(s), "Ghost"));
            btns.Children.Add(Ui.Button("Export", () =>
            {
                var dlg = new SaveFileDialog { FileName = s.FileName, Filter = "OUROBOROS snapshot (*.json)|*.json" };
                if (dlg.ShowDialog() == true) AppState.Snapshots.Export(s, dlg.FileName!);
            }, "Ghost"));
            btns.Children.Add(Ui.Button("Delete", () => { if (Dialog.Confirm("Delete snapshot?", s.Name, "Delete", danger: true)) { AppState.Snapshots.Delete(s); Render(); } }, "Ghost"));
            DockPanel.SetDock(btns, Dock.Right);
            row.Children.Add(btns);
            row.Children.Add(new TextBlock { Text = $"{L.T(s.Name)}  ·  {s.Values.Count} {L.S("values", "valores")}", VerticalAlignment = VerticalAlignment.Center });
            _body.Children.Add(row);
        }

        _body.Children.Add(Ui.H2("System Restore"));
        _body.Children.Add(Ui.Muted("A Windows restore point covers the registry and system files, which is more than a snapshot. Use it before large changes."));
        var rp = Ui.Button("Create restore point now", () =>
        {
            if (!Changes.EnsureAdmin(true)) return;
            var (ok, msg) = Changes.Busy(() => RestorePoint.Create($"OUROBOROS {AppState.Version} manual"));
            AppState.Store.AppendHistory(ok ? "restore-point" : "restore-point-failed", "System Restore", msg);
            Dialog.Info(ok ? "Restore point created" : "Restore point not created", msg);
            Render();
        });
        rp.HorizontalAlignment = HorizontalAlignment.Left;
        rp.Margin = new Thickness(0, 8, 0, 0);
        _body.Children.Add(rp);

        _body.Children.Add(Ui.H2("History"));
        var hist = AppState.Store.ReadHistory();
        if (hist.Count == 0) _body.Children.Add(Ui.Muted("No history yet."));
        foreach (var h in Enumerable.Reverse(hist).Take(150))
            _body.Children.Add(new TextBlock { Text = $"{h.TimeUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss}   {ActionText(h.Action),-22} {L.T(h.Detail)}", Style = Ui.St("MutedText"), FontFamily = (System.Windows.Media.FontFamily)Application.Current.Resources["MonoFont"], FontSize = 11.5, TextWrapping = TextWrapping.NoWrap });
    }

    private void Compare(SystemSnapshot s)
    {
        var diffs = AppState.Snapshots.Diff(s);
        if (diffs.Count == 0) { Dialog.Info("No differences", "Every recorded value still matches this snapshot."); return; }
        var win = Ui.Sheet($"{L.S("Compare", "Comparar")}: {L.T(s.Name)}", 960, 620, this);
        var boxes = new List<(CheckBox Box, SnapshotDiff Diff)>();
        var list = new StackPanel { Margin = new Thickness(12) };
        foreach (var d in diffs)
        {
            var cb = new CheckBox { Content = new TextBlock { Text = $"{d.Saved.Target}\n   {L.S("snapshot", "snapshot")}: {SnapshotService.SavedData(d.Saved)}    {L.S("now", "agora")}: {d.Current}", FontFamily = (System.Windows.Media.FontFamily)Application.Current.Resources["MonoFont"], FontSize = 12 }, Margin = new Thickness(0, 3, 0, 3) };
            boxes.Add((cb, d));
            list.Children.Add(cb);
        }
        var dock = new DockPanel();
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12) };
        bar.Children.Add(Ui.Muted($"{diffs.Count} value(s) differ. Tick the ones to put back to the snapshot value.  "));
        bar.Children.Add(Ui.Button("Restore ticked values", () =>
        {
            var picked = boxes.Where(b => b.Box.IsChecked == true).Select(b => b.Diff.Saved).ToList();
            if (picked.Count == 0) return;
            if (!Changes.EnsureAdmin(picked.Any(p => !p.Target.StartsWith(@"HKCU\")))) return;
            if (picked.Any(p => AppState.Engine.Applied.Values.Any(a => a.Originals.Any(o => string.Equals(o.Target, p.Target, StringComparison.OrdinalIgnoreCase))))
                && !Dialog.Confirm("Some values belong to applied tweaks", "Restoring them here leaves those tweaks marked as applied but reverted. Prefer restoring the tweaks themselves. Continue?", "Continue"))
                return;
            var errors = AppState.Snapshots.RestoreValues(picked);
            Dialog.Info(errors.Count == 0 ? "Values restored" : "Some values failed", errors.Count == 0 ? $"{picked.Count} value(s) restored. Service changes take effect after restart." : string.Join("\n", errors));
            win.Close();
            Changes.NotifyChanged();
        }, "Primary"));
        DockPanel.SetDock(bar, Dock.Top);
        dock.Children.Add(bar);
        dock.Children.Add(new ScrollViewer { Content = list });
        win.Content = dock;
        win.ShowDialog();
    }
    private static string ActionText(string a) => a switch
    {
        "apply" => L.S("applied", "aplicado"), "restore" => L.S("restored", "restaurado"),
        "apply-failed" => L.S("not applied", "não aplicado"), "restore-failed" => L.S("not fully restored", "não restaurado por completo"),
        "update" => L.S("updated", "atualizado"), "update-failed" => L.S("not updated", "não atualizado"), "reapply" => L.S("reapplied", "reaplicado"),
        "app-removed" => L.S("app removed", "app removido"), "app-reinstalled" => L.S("app installed again", "app instalado de novo"),
        "restore-point" => L.S("restore point", "ponto de restauração"), "journal-recovered" => L.S("recovered after a crash", "recuperado após uma falha"),
        "windows-default" => L.S("Windows default used", "padrão do Windows usado"), "snapshot" => L.S("snapshot", "snapshot"),
        "snapshot-restore" => L.S("snapshot values restored", "valores do snapshot restaurados"), "cleanup" => L.S("files cleaned", "arquivos limpos"),
        "network-backup-restored" => L.S("network backup restored", "backup da rede restaurado"), "network-backup-failed" => L.S("network backup not fully restored", "backup da rede não restaurado por completo"),
        "damaged-file" => L.S("damaged file replaced", "arquivo danificado substituído"),
        "restore-point-failed" => L.S("restore point skipped", "ponto de restauração pulado"), _ => a
    };
}
