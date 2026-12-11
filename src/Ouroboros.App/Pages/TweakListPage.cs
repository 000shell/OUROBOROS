using System.Windows;
using System.Windows.Controls;
using Ouroboros.App.Infrastructure;
using Ouroboros.Core.Engine;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.App.Pages;

/// <summary>A list of database tweaks for one or more categories, each with full information and individual controls.</summary>
public sealed class TweakListPage : UserControl
{
    private readonly string[]? _categories;
    private readonly StackPanel _body;
    private readonly TextBox _search = new() { Width = 260, ToolTip = "Filter by name or description" };
    private readonly CheckBox _showAll = new() { Content = "Show unsupported", Margin = new Thickness(14, 0, 0, 0) };
    private readonly HashSet<string> _selected = new(StringComparer.OrdinalIgnoreCase);
    private readonly Button _applySelected;

    private readonly string? _note;

    /// <param name="note">Optional explanation shown above the list (concepts, vendor guidance).</param>
    public TweakListPage(string title, string subtitle, string[]? categories, string? note = null)
    {
        _categories = categories;
        _note = note;
        var (root, body, toolbar) = Ui.Page(title, subtitle);
        _body = body;
        toolbar.Children.Add(new TextBlock { Text = "Search", Style = Ui.St("MutedText"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        toolbar.Children.Add(_search);
        toolbar.Children.Add(_showAll);
        _applySelected = Ui.Button("Apply selected", ApplySelected, "Primary");
        _applySelected.Margin = new Thickness(14, 0, 0, 0);
        _applySelected.IsEnabled = false;
        toolbar.Children.Add(_applySelected);
        _search.TextChanged += (_, _) => Render();
        _showAll.Checked += (_, _) => Render();
        _showAll.Unchecked += (_, _) => Render();
        Content = root;
        Changes.Changed += OnChanged;
        Unloaded += (_, _) => Changes.Changed -= OnChanged;
        Render();
    }

    private void OnChanged() { _selected.Clear(); Render(); }

    private void ApplySelected() => Changes.Apply(_selected.ToList());

    private void Render()
    {
        _body.Children.Clear();
        var engine = AppState.Engine;
        var q = _search.Text.Trim();
        if (_note is not null)
            _body.Children.Add(Ui.Panel(new TextBlock { Text = _note, Style = Ui.St("MutedText"), TextWrapping = TextWrapping.Wrap }, new Thickness(0, 0, 0, 14)));
        var tweaks = AppState.AllTweaks
            .Where(t => _categories is null || _categories.Contains(t.Category))
            .Where(t => q.Length == 0 || t.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || t.Description.Contains(q, StringComparison.OrdinalIgnoreCase))
            .Select(t => (Tweak: t, Eval: engine.Evaluate(t.Id)))
            .ToList();
        var hidden = tweaks.Count(x => x.Eval.State is Compatibility.Unsupported or Compatibility.NotDetected);
        if (!_showAll.IsChecked.GetValueOrDefault())
            tweaks = tweaks.Where(x => x.Eval.State is not (Compatibility.Unsupported or Compatibility.NotDetected) || engine.IsApplied(x.Tweak.Id)).ToList();

        string? lastCategory = null;
        foreach (var (t, ev) in tweaks.OrderBy(x => x.Tweak.Category).ThenBy(x => x.Tweak.Name))
        {
            if (_categories is null && t.Category != lastCategory) { _body.Children.Add(Ui.H2(t.Category)); lastCategory = t.Category; }
            _body.Children.Add(Row(t, ev));
        }
        if (tweaks.Count == 0) _body.Children.Add(Ui.Muted("No optimization in this category applies to this PC."));
        if (hidden > 0 && !_showAll.IsChecked.GetValueOrDefault())
            _body.Children.Add(new TextBlock { Text = $"{hidden} item(s) hidden because they do not apply to this PC. Tick \"Show unsupported\" to see why.", Style = Ui.St("MutedText"), Margin = new Thickness(0, 12, 0, 0) });
        _applySelected.IsEnabled = _selected.Count > 0;
    }

    private UIElement Row(TweakDefinition t, Evaluation ev)
    {
        var engine = AppState.Engine;
        var applied = engine.IsApplied(t.Id);
        var alreadySet = !applied && engine.IsInTargetState(t.Id);
        var applicable = TweakEngine.IsApplicable(ev.State);

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var pick = new CheckBox { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 12, 0), IsEnabled = applicable && !applied && !alreadySet, ToolTip = "Select for \"Apply selected\"" };
        pick.IsChecked = _selected.Contains(t.Id);
        pick.Checked += (_, _) => { _selected.Add(t.Id); _applySelected.IsEnabled = true; };
        pick.Unchecked += (_, _) => { _selected.Remove(t.Id); _applySelected.IsEnabled = _selected.Count > 0; };
        AutomationName(pick, t.Name);
        grid.Children.Add(pick);

        var left = new StackPanel();
        left.Children.Add(new TextBlock { Text = t.Name, FontWeight = FontWeights.SemiBold, FontSize = 14 });
        left.Children.Add(new TextBlock { Text = t.Description, Style = Ui.St("MutedText"), Margin = new Thickness(0, 2, 0, 6) });
        var badges = new WrapPanel();
        badges.Children.Add(Ui.Badge(Ui.CompatText(ev.State), Ui.CompatTone(ev.State), ev.Reason));
        var (et, tone, tip) = Ui.EvidenceBadge(t.Evidence);
        badges.Children.Add(Ui.Badge(et, tone, tip));
        badges.Children.Add(Ui.Badge($"Risk: {t.Risk}", t.Risk == Risk.High ? "Danger" : t.Risk == Risk.Medium ? "Warning" : "Muted"));
        if (t.RequiresAdmin) badges.Children.Add(Ui.Badge("Admin", "Muted", "Needs administrator rights."));
        if (t.RequiresRestart) badges.Children.Add(Ui.Badge("Restart", "Muted", "Takes effect after a restart."));
        if (t.SecurityWarning is not null) badges.Children.Add(Ui.Badge("Security", "Danger", t.SecurityWarning));
        if (t.AntiCheatNote is not null) badges.Children.Add(Ui.Badge("Anti-cheat", "Warning", t.AntiCheatNote));
        left.Children.Add(badges);

        var info = Details(t, ev);
        info.Visibility = Visibility.Collapsed;
        left.Children.Add(info);
        Grid.SetColumn(left, 1);
        grid.Children.Add(left);

        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(12, 0, 0, 0) };
        var status = new TextBlock
        {
            Text = applied ? "Applied" : alreadySet ? "Already set" : "", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0),
            Foreground = Ui.Br(applied ? "Success" : "Muted"), FontSize = 12,
            ToolTip = alreadySet ? "This PC already has the target value. Nothing to change." : null
        };
        right.Children.Add(status);
        var infoBtn = Ui.Button("Info", () => info.Visibility = info.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible, "Ghost");
        infoBtn.ToolTip = "What it does, what it changes and how to undo it";
        AutomationName(infoBtn, $"Information about {t.Name}");
        right.Children.Add(infoBtn);
        Button action = applied
            ? Ui.Button("Restore", () => Changes.Restore([t.Id]))
            : Ui.Button("Apply", () => Changes.Apply([t.Id]), "Primary");
        action.Margin = new Thickness(6, 0, 0, 0);
        action.MinWidth = 80;
        action.IsEnabled = applied || (applicable && !alreadySet);
        AutomationName(action, $"{(applied ? "Restore" : "Apply")} {t.Name}");
        right.Children.Add(action);
        Grid.SetColumn(right, 2);
        grid.Children.Add(right);

        return new Border { Child = grid, BorderBrush = Ui.Br("Line"), BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(0, 12, 0, 12) };
    }

    private static void AutomationName(DependencyObject o, string name) => System.Windows.Automation.AutomationProperties.SetName(o, name);

    /// <summary>The mandatory information panel (spec 27).</summary>
    public static FrameworkElement Details(TweakDefinition t, Evaluation ev)
    {
        var rows = new List<(string, string)>
        {
            ("What it does", t.Description),
            ("What it changes", t.Technical),
            ("Expected benefit", t.Benefits.Length > 0 ? t.Benefits : "—"),
            ("Possible disadvantages", t.Drawbacks.Length > 0 ? t.Drawbacks : "—"),
        };
        if (t.SideEffects.Length > 0) rows.Add(("Side effects", t.SideEffects));
        rows.Add(("Compatibility on this PC", $"{Ui.CompatText(ev.State)}: {ev.Reason}"));
        rows.Add(("Evidence", Ui.EvidenceBadge(t.Evidence).Tip));
        rows.Add(("Supported Windows", t.WindowsVersions));
        rows.Add(("Administrator rights", t.RequiresAdmin ? "Required" : "Not required"));
        rows.Add(("Restart needed", t.RequiresRestart ? "Yes" : "No"));
        rows.Add(("How to undo", "Press Restore here or in the Restore Center. OUROBOROS stored the original value of every setting before changing it, including settings that did not exist."));
        if (t.DependsOn.Length > 0) rows.Add(("Depends on", string.Join(", ", t.DependsOn.Select(d => AppState.Engine.TryGet(d)?.Name ?? d))));
        if (t.ConflictsWith.Length > 0) rows.Add(("Conflicts with", string.Join(", ", t.ConflictsWith.Select(d => AppState.Engine.TryGet(d)?.Name ?? d))));
        if (t.References.Length > 0) rows.Add(("References", string.Join("\n", t.References)));
        rows.Add(("Tweak ID", t.Id));
        return new Border
        {
            Margin = new Thickness(0, 10, 0, 0), Padding = new Thickness(14), CornerRadius = new CornerRadius(6),
            Background = Ui.Br("Surface"), BorderBrush = Ui.Br("Line"), BorderThickness = new Thickness(1),
            Child = Ui.KeyValues(rows, 190)
        };
    }
}
