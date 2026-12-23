using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Ouroboros.App.Infrastructure;
using Ouroboros.App.Stages;
using Ouroboros.Core.Engine;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.App.Pages;

/// <summary>Tweak cards in two columns. The keyboard page shows the drawn keyboard above them, the mouse page the drawn mouse beside them.</summary>
public sealed class TweakListPage : UserControl
{
    public enum Model { None, Keyboard, Mouse }

    private static int _opened;

    private readonly Func<TweakDefinition, bool> _belongs;
    private readonly bool _everything;
    private readonly Model _model;
    private readonly UniformGrid _grid = new() { Columns = 2, VerticalAlignment = VerticalAlignment.Top };
    private readonly StackPanel _list = new() { Margin = new(32, 4, 14, 14) };
    private readonly ScrollViewer _scroll;
    private readonly TextBlock _empty = Ui.Muted("");
    private readonly Button _recommended;
    private readonly TextBox? _search;
    private readonly CheckBox? _showAll;
    private readonly RowDefinition _stageRow = new() { Height = new(0) }, _listRow = new();

    public KeyboardStage? Keyboard { get; }
    public MouseStage? Mouse { get; }
    public KeyRepeatTest? RepeatTest { get; }
    public IReadOnlyList<TweakCard> Cards => _cards;
    public ScrollViewer Scroller => _scroll;
    private List<TweakCard> _cards = [];

    /// <param name="belongs">Which tweaks the page shows; null shows all of them, with a search box.</param>
    /// <param name="top">Optional tools above the cards (the internet tools on Network).</param>
    public TweakListPage(string title, Func<TweakDefinition, bool>? belongs, Model model = Model.None, UIElement? top = null)
    {
        _everything = belongs is null;
        _belongs = belongs ?? (_ => true);
        _model = model;

        var header = new DockPanel { Margin = new(32, 18, 28, 12), LastChildFill = false, MinHeight = 40 };
        header.Children.Add(new TextBlock { Text = title, Style = Ui.St("H1"), VerticalAlignment = VerticalAlignment.Center });
        _recommended = Ui.Button("", () => Changes.Apply(Recommended()), "Primary");
        _recommended.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(_recommended, Dock.Right);
        header.Children.Add(_recommended);
        if (_everything)
        {
            _showAll = new CheckBox { Content = "Show unsupported", VerticalAlignment = VerticalAlignment.Center, Margin = new(0, 0, 16, 0) };
            _showAll.Click += (_, _) => Build();
            DockPanel.SetDock(_showAll, Dock.Right);
            header.Children.Add(_showAll);
            var hint = new TextBlock { Text = L.S("Search", "Buscar"), Foreground = Ui.Br("Muted"), Margin = new(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
            _search = new TextBox { Width = 250, Height = 38, Padding = new(12, 0, 12, 0), VerticalContentAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(_search, L.S("Search", "Buscar"));
            _search.TextChanged += (_, _) => { hint.Visibility = _search.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden; Build(); };
            var box = new Grid { Margin = new(0, 0, 16, 0), Children = { _search, hint } };
            DockPanel.SetDock(box, Dock.Right);
            header.Children.Add(box);
        }

        if (top is not null) _list.Children.Add(top);
        _list.Children.Add(_grid);
        _list.Children.Add(_empty);
        _scroll = new ScrollViewer { Content = _list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };

        var root = new Grid();
        root.RowDefinitions.Add(new() { Height = GridLength.Auto });
        root.RowDefinitions.Add(_stageRow);
        root.RowDefinitions.Add(_listRow);
        root.ColumnDefinitions.Add(new() { Width = new(2, GridUnitType.Star) });
        root.ColumnDefinitions.Add(new() { Width = model == Model.Mouse ? new(1, GridUnitType.Star) : new(0) });
        root.Children.Add(header);
        Grid.SetRow(_scroll, 2);
        root.Children.Add(_scroll);
        if (model == Model.Keyboard)
        {
            Keyboard = new KeyboardStage();
            RepeatTest = new KeyRepeatTest { Margin = new(0, 0, 16, 0) };
            DockPanel.SetDock(RepeatTest, Dock.Right);
            header.Children.Add(RepeatTest);
            var view = new Viewbox { Child = Keyboard, Margin = new(28, 0, 28, 16) };
            Grid.SetRow(view, 1);
            root.Children.Add(view);
            root.SizeChanged += (_, _) =>
            {
                // Two rows of cards when they fit; the keyboard never gets smaller than it can be read.
                double free = root.ActualHeight - header.ActualHeight - header.Margin.Top - header.Margin.Bottom;
                double whole = (root.ActualWidth - 56) * Keyboard.Height / Keyboard.Width + 16;
                double cards = Math.Max(free - whole, Math.Clamp(free - 250, TweakCard.Row * 0.8, 2 * TweakCard.Row + 18));
                _stageRow.Height = new(1, GridUnitType.Star);
                _listRow.Height = new(cards);
            };
        }
        else if (model == Model.Mouse)
        {
            Mouse = new MouseStage();
            var view = new Viewbox { Child = Mouse, Margin = new(-30, 12, 6, 18), IsHitTestVisible = false };
            Grid.SetColumn(view, 1);
            Grid.SetRowSpan(view, 3);
            root.Children.Add(view);
            _scroll.SizeChanged += (_, _) => FitTallCards();
        }
        Content = root;

        Changes.Changed += OnChanged;
        Loaded += (_, _) => Keyboard?.Enter(Share());
        Unloaded += (_, _) => { Changes.Changed -= OnChanged; Keyboard?.Clear(); };
        Build();
    }

    private void FitTallCards()
    {
        var h = Math.Clamp(_scroll.ActualHeight / 2 - 20, 256, 320);
        foreach (var c in _cards) c.Height = h;
    }

    private List<string> Recommended() => Optimizer.Pending(Optimizer.Items(), Optimizer.Balanced).Select(i => i.Tweak).Where(_belongs).Select(t => t.Id).ToList();

    private double Share() => _cards.Count == 0 ? 0 : _cards.Count(c => c.Applied) / (double)_cards.Count;

    private bool Visible(TweakDefinition t)
    {
        if (!_belongs(t)) return false;
        if (_search?.Text.Trim() is { Length: > 0 } q && !new[] { t.Name, L.T(t.Name), t.Summary, L.T(t.Summary), t.TechnicalName }.Any(x => x.Contains(q, StringComparison.OrdinalIgnoreCase))) return false;
        return _showAll?.IsChecked == true || AppState.Engine.IsApplied(t.Id)
            || AppState.Engine.Evaluate(t.Id).State is not (Compatibility.Unsupported or Compatibility.NotDetected);
    }

    private void Build()
    {
        foreach (var c in _cards) if (c.GearPanel is { } open) open.IsOpen = false;
        _grid.Children.Clear();
        // Recommended ones first; the order stays while the page is open, so a card never jumps away after a click.
        var pending = Recommended().ToHashSet();
        var tweaks = AppState.AllTweaks.Where(Visible).OrderByDescending(t => pending.Contains(t.Id));
        _cards = (_everything ? tweaks.ThenBy(t => L.T(t.Name), StringComparer.CurrentCulture) : tweaks.ThenBy(Rank)).Select(t => new TweakCard(t, _model == Model.Mouse)).ToList();
        var how = (Anim.Entrance)(_opened++ % Enum.GetValues<Anim.Entrance>().Length);
        for (int i = 0; i < _cards.Count; i++)
        {
            var c = _cards[i];
            _grid.Children.Add(c);
            if (i < 10 && _search?.IsKeyboardFocused != true) Anim.Appear(c, how, i * 35, i % 2 == 0);
            if (Keyboard is not null && c.GearPanel is { } gear) gear.Chosen += () => Keyboard.Play(c.Tweak.Id, true, Share());
        }
        FitIfTall();
        UpdateHeader();
    }

    private void FitIfTall() { if (_model == Model.Mouse) FitTallCards(); }

    /// <summary>Database order, with everyday keyboard and mouse tweaks before the rarer ones.</summary>
    private static int Rank(TweakDefinition t)
    {
        string[] first = [KeyRepeat.Fast, KeyRepeat.Turbo, "input.stickykeys.shortcut-off", "input.language-hotkey.off", "input.filterkeys.shortcut-off"];
        var i = Array.IndexOf(first, t.Id);
        return i >= 0 ? i : first.Length;
    }

    private void UpdateHeader()
    {
        var n = Recommended().Count;
        _recommended.Content = L.S($"Apply recommended ({n})", $"Aplicar recomendados ({n})");
        _recommended.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
        _empty.Text = _search?.Text.Length > 0 ? L.S("No option found.", "Nenhuma opção encontrada.") : L.S("This PC has nothing to adjust here.", "Não há nada para ajustar aqui neste computador.");
        _empty.Visibility = _cards.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Cards are updated in place, so each one can show its own change.</summary>
    private void OnChanged()
    {
        // A device tweak can appear or go (a repair that is no longer needed).
        if (!AppState.AllTweaks.Where(Visible).Select(t => t.Id).ToHashSet().SetEquals(_cards.Select(c => c.Tweak.Id))) Build();
        TweakCard? applied = null, undone = null;
        foreach (var c in _cards)
            if (c.Refresh(true)) { if (c.Applied) applied ??= c; else undone ??= c; }
        if ((applied ?? undone) is { } shown)
        {
            Keyboard?.Play(shown.Tweak.Id, applied is not null, Share());
            Mouse?.Play(shown.Tweak.Id, applied is not null);
        }
        UpdateHeader();
    }

    // ---------- the real keyboard and mouse, passed on by the window ----------

    public void RealKey(KeyEventArgs e, bool down) => Keyboard?.RealKey(e, down);
    public void RealButton(MouseButton b, bool down) => Mouse?.Press(b, down);
    public void RealWheel(int delta) => Mouse?.Wheel(delta);
    public void ReleaseAll() { Keyboard?.ReleaseAll(); Mouse?.ReleaseAll(); }
}
