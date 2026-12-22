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
    private readonly Border? _about;
    private readonly UIElement? _top;

    /// <param name="note">Optional explanation shown above the list (concepts, vendor guidance).</param>
    /// <param name="top">Optional panel shown above the list (for example the internet tools on Network).</param>
    public TweakListPage(string title, string subtitle, string[]? categories, string? note = null, UIElement? top = null)
    {
        _categories = categories;
        _top = top;
        _note = note;
        var (root, body, toolbar) = Ui.Page(title, subtitle);
        _body = body;
        toolbar.Children.Add(new TextBlock { Text = "Search", Style = Ui.St("MutedText"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        toolbar.Children.Add(_search);
        toolbar.Children.Add(_showAll);
        if (note is not null)
        {
            // Background reading stays out of the way until asked for.
            _about = Ui.Panel(new TextBlock { Text = note, Style = Ui.St("MutedText"), TextWrapping = TextWrapping.Wrap }, new Thickness(0, 0, 0, 14));
            _about.Visibility = Visibility.Collapsed;
            var about = Ui.Button("About this page", () => Ui.Toggle(_about), "Ghost");
            about.Margin = new Thickness(8, 0, 0, 0);
            toolbar.Children.Add(about);
        }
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

    private HashSet<string> _recommended = [];

    private void OnChanged() { _selected.Clear(); Render(); }

    private static UIElement Hint(HashSet<string> ids)
    {
        var row = new DockPanel();
        bool any = ids.Count > 0;
        if (any)
        {
            var go = Ui.Button(L.S("Apply recommended", "Aplicar recomendadas"), () => Changes.Apply(ids.ToList()), "Primary");
            go.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(go, Dock.Right);
            row.Children.Add(go);
        }
        var icon = new Border
        {
            Width = 34, Height = 34, CornerRadius = new CornerRadius(11), Background = Ui.Tint(any ? "Warning" : "Success", 0x26), VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = any ? "\uE7BA" : "\uE73E", FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets"), FontSize = 15, Foreground = Ui.Br(any ? "Warning" : "Success"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        };
        row.Children.Add(icon);
        var t = new StackPanel { Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        t.Children.Add(new TextBlock
        {
            Text = any ? L.S($"{ids.Count} recommended improvement(s) for this PC", $"{ids.Count} melhoria(s) recomendada(s) para este PC")
                       : L.S("This category is optimized", "Esta categoria está otimizada"),
            FontWeight = FontWeights.Bold, FontSize = 14.5
        });
        t.Children.Add(Ui.Muted(any ? L.S("Marked with \"Recommended\" below. Safe, and each one can be undone.", "Marcadas com \"Recomendado\" abaixo. Seguras, e cada uma pode ser desfeita.")
                                    : L.S("Nothing recommended is left here. Extra options below are optional.", "Não falta nada recomendado aqui. As opções abaixo são extras.")));
        row.Children.Add(t);
        return new Border
        {
            Child = row, Style = Ui.St("Card"), BorderBrush = Ui.Tint(any ? "Warning" : "Success", 0x55), Background = Ui.Tint(any ? "Warning" : "Success", 0x0E),
            Margin = new Thickness(0, 0, 0, 14)
        };
    }

    private void ApplySelected() => Changes.Apply(_selected.ToList());

    private void Render()
    {
        _body.Children.Clear();
        var engine = AppState.Engine;
        var q = _search.Text.Trim();
        if (_about is not null) _body.Children.Add(_about);
        if (_top is not null) _body.Children.Add(_top);
        // Hint: what this page can still improve on this PC, with one button.
        var recommended = Optimizer.Pending(Optimizer.Items(), Optimizer.Balanced, _categories).Select(i => i.Tweak.Id).ToHashSet();
        _recommended = recommended;
        if (_categories is not null && q.Length == 0) _body.Children.Add(Hint(recommended));
        var tweaks = AppState.AllTweaks
            .Where(t => _categories is null || _categories.Contains(t.Category))
            .Where(t => q.Length == 0 || new[] { t.Name, L.T(t.Name), t.Summary, L.T(t.Summary), t.TechnicalName, t.Description }.Any(x => x.Contains(q, StringComparison.OrdinalIgnoreCase)))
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
            _body.Children.Add(new TextBlock { Text = $"{hidden} hidden (not for this PC).", Style = Ui.St("MutedText"), Margin = new Thickness(0, 12, 0, 0) });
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
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        // The tweak's own object in its page color; a check marks what is already in place.
        var cardIcon = Ui.Spot(t.Category, 40, glyph: Ui.TweakGlyph(t));
        cardIcon.VerticalAlignment = VerticalAlignment.Top;
        cardIcon.Margin = new Thickness(0, 0, 14, 0);
        if (applied || alreadySet)
            cardIcon.Children.Add(new Border
            {
                Width = 17, Height = 17, CornerRadius = new CornerRadius(9), Background = Ui.Br("Success"), HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, -4, -4), BorderBrush = Ui.Br("Surface"), BorderThickness = new Thickness(2),
                Child = new TextBlock { Text = "\uE73E", FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets"), FontSize = 8, Foreground = Ui.Br("Bg"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            });
        Grid.SetColumn(cardIcon, 1);
        grid.Children.Add(cardIcon);

        var pick = new CheckBox { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 12, 0), IsEnabled = applicable && !applied && !alreadySet, ToolTip = "Select for \"Apply selected\"" };
        pick.IsChecked = _selected.Contains(t.Id);
        pick.Checked += (_, _) => { _selected.Add(t.Id); _applySelected.IsEnabled = true; };
        pick.Unchecked += (_, _) => { _selected.Remove(t.Id); _applySelected.IsEnabled = _selected.Count > 0; };
        AutomationName(pick, t.Name);
        grid.Children.Add(pick);

        var left = new StackPanel();
        left.Children.Add(new TextBlock { Text = t.Name, FontWeight = FontWeights.Bold, FontSize = 14.5 });
        left.Children.Add(new TextBlock { Text = t.Summary.Length > 0 ? t.Summary : Short(t.Description), Style = Ui.St("MutedText"), Margin = new Thickness(0, 2, 0, 6) });
        var badges = new WrapPanel();
        // Only badges that change a decision; the rest is in Info.
        if (_recommended.Contains(t.Id)) badges.Children.Add(Ui.Badge(L.S("Recommended", "Recomendado"), "Warning", glyph: "E734", tip: L.S("Part of the Balanced preset and not yet applied on this PC.", "Faz parte do preset Equilibrado e ainda não foi aplicado neste PC.")));
        var (et, tone, tip) = Ui.EvidenceBadge(t.Evidence);
        var (gain, gainTone, gainTip) = Ui.GainBadge(t);
        badges.Children.Add(Ui.Badge(gain, gainTone, gainTip, "EC4A"));
        if (t.Lab is null && t.Evidence != Evidence.NotPerformance) badges.Children.Add(Ui.Badge(et, tone, tip, "E946"));
        if (ev.State is not (Compatibility.Compatible or Compatibility.HardwareSpecific) && Ui.CompatText(ev.State) != et)
            badges.Children.Add(Ui.Badge(Ui.CompatText(ev.State), Ui.CompatTone(ev.State), ev.Reason, "E7BA"));
        if (t.Risk != Risk.Low) badges.Children.Add(Ui.Badge($"Risk: {t.Risk}", t.Risk == Risk.High ? "Danger" : "Warning", glyph: "E7BA"));
        if (engine.NeedsUpdate(t.Id)) badges.Children.Add(Ui.Badge(L.S("Improved in this version", "Melhorado nesta versão"), "Warning", L.S("You applied this with an older version. This one changes more settings to make it work on newer Windows.", "Você aplicou este ajuste com uma versão antiga. Esta muda mais configurações para ele funcionar em Windows mais novos."), "E777"));
        if (t.Optional) badges.Children.Add(Ui.Badge(L.S("Optional", "Opcional"), "Muted", L.S("A matter of taste. No preset applies it.", "Questão de gosto. Nenhum preset aplica."), "E734"));
        if (t.UsesMoreBattery && AppState.Hardware.IsLaptop) badges.Children.Add(Ui.Badge(L.S("Uses more battery", "Gasta mais bateria"), "Warning", L.S("Not recommended on this laptop: it shortens battery time.", "Não recomendado neste notebook: a bateria dura menos."), "E83F"));
        if (t.RequiresRestart) badges.Children.Add(Ui.Badge("Restart", "Muted", "Takes effect after a restart.", "E777"));
        if (t.SecurityWarning is not null) badges.Children.Add(Ui.Badge("Security", "Danger", t.SecurityWarning, "EA18"));
        if (t.AntiCheatNote is not null) badges.Children.Add(Ui.Badge("⚠ Anti-cheat", "Warning", t.AntiCheatNote));
        left.Children.Add(badges);

        var info = Details(t, ev);
        info.Visibility = Visibility.Collapsed;
        left.Children.Add(info);
        Grid.SetColumn(left, 2);
        grid.Children.Add(left);

        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(12, 0, 0, 0) };
        var status = new TextBlock
        {
            Text = applied ? "Applied" : alreadySet ? "Already set" : "", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0),
            Foreground = Ui.Br(applied ? "Success" : "Muted"), FontSize = 12,
            ToolTip = alreadySet ? "This PC already has the target value. Nothing to change." : null
        };
        right.Children.Add(status);
        var infoBtn = Ui.Button("Info", () => Ui.Toggle(info), "Ghost");
        infoBtn.ToolTip = "What it does, what it changes and how to undo it";
        AutomationName(infoBtn, $"Information about {t.Name}");
        right.Children.Add(infoBtn);
        if (engine.NeedsUpdate(t.Id))
        {
            var upd = Ui.Button(L.S("Update", "Atualizar"), () => Changes.Update(t.Id), "Primary");
            upd.Margin = new Thickness(6, 0, 0, 0);
            AutomationName(upd, $"Update {t.Name}");
            right.Children.Add(upd);
        }
        Button action = applied
            ? Ui.Button("Restore", () => Changes.Restore([t.Id]))
            : Ui.Button("Apply", () => Changes.Apply([t.Id]), "Primary");
        action.Margin = new Thickness(6, 0, 0, 0);
        action.MinWidth = 80;
        action.IsEnabled = applied || (applicable && !alreadySet);
        AutomationName(action, $"{(applied ? "Restore" : "Apply")} {t.Name}");
        right.Children.Add(action);
        Grid.SetColumn(right, 3);
        grid.Children.Add(right);

        return new Border { Child = grid, Style = Ui.St("Card") };
    }

    /// <summary>First sentence only: cards stay short, the full text is in Info.</summary>
    private static string Short(string text)
    {
        var i = text.IndexOf(". ", StringComparison.Ordinal);
        return i > 0 ? text[..(i + 1)] : text;
    }

    private static void AutomationName(DependencyObject o, string name) => System.Windows.Automation.AutomationProperties.SetName(o, name);

    /// <summary>The mandatory information panel (spec 27).</summary>
    public static FrameworkElement Details(TweakDefinition t, Evaluation ev)
    {
        var rows = new List<(string, string)>();
        if (t.TechnicalName.Length > 0) rows.Add(("Technical name", L.T(t.TechnicalName)));
        rows.AddRange(new List<(string, string)>
        {
            ("What it does", t.Description),
            ("What it changes", t.Technical),
            ("Expected benefit", t.Benefits.Length > 0 ? t.Benefits : "—"),
            ("Possible disadvantages", t.Drawbacks.Length > 0 ? t.Drawbacks : "—"),
        });
        if (t.SideEffects.Length > 0) rows.Add(("Side effects", t.SideEffects));
        rows.Add(("Compatibility on this PC", $"{L.T(Ui.CompatText(ev.State))}: {L.T(ev.Reason)}"));
        rows.Add(("Evidence", Ui.EvidenceBadge(t.Evidence).Tip));
        rows.Add((L.S("FPS gain", "Ganho de FPS"), Ui.GainBadge(t).Text));
        if (t.AntiCheatNote is not null) rows.Add((L.S("⚠ Anti-cheat", "⚠ Anti-cheat"), t.AntiCheatNote));
        if (t.Lab is not null) rows.Add((L.S("Lab result", "Resultado no laboratório"), t.Lab));
        rows.Add(("Risk", t.Risk.ToString()));
        rows.Add(("Supported Windows", t.WindowsVersions));
        rows.Add(("Administrator rights", t.RequiresAdmin ? "Required" : "Not required"));
        rows.Add(("Restart needed", t.RequiresRestart ? "Yes" : "No"));
        rows.Add(("How to undo", "Press Restore here or in the Restore Center. OUROBOROS stored the original value of every setting before changing it, including settings that did not exist."));
        if (t.DependsOn.Length > 0) rows.Add(("Depends on", string.Join(", ", t.DependsOn.Select(d => AppState.Engine.TryGet(d)?.Name ?? d))));
        if (t.ConflictsWith.Length > 0) rows.Add(("Conflicts with", string.Join(", ", t.ConflictsWith.Select(d => AppState.Engine.TryGet(d)?.Name ?? d))));
        if (t.UsesMoreBattery) rows.Add((L.S("Battery", "Bateria"), L.S("Uses more power. OUROBOROS does not recommend it on laptops.", "Gasta mais energia. O OUROBOROS não recomenda em notebooks.")));
        rows.Add(("Tweak ID", t.Id));
        var content = new StackPanel { Children = { Ui.KeyValues(rows, 190) } };
        content.Children.Add(new TextBlock { Text = L.S("Official source", "Fonte oficial"), Style = Ui.St("MutedText"), Margin = new Thickness(0, 10, 0, 2) });
        if (t.References.Length == 0)
            content.Children.Add(Ui.Muted(L.S("The maker has no page for this setting. OUROBOROS checks after applying that the value was kept.", "O fabricante não tem página sobre esta configuração. O OUROBOROS confere, depois de aplicar, se o valor ficou gravado.")));
        foreach (var url in t.References) content.Children.Add(Ui.Link(url));
        return new Border
        {
            Margin = new Thickness(0, 12, 0, 0), Padding = new Thickness(16), CornerRadius = new CornerRadius(12),
            Background = Ui.Br("Bg"), BorderBrush = Ui.Br("Line"), BorderThickness = new Thickness(1),
            Child = content
        };
    }
}
