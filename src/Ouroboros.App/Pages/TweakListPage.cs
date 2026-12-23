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

/// <summary>Tweak cards in two columns, with a filter on long pages. The keyboard page shows the drawn keyboard above them, the mouse page the drawn mouse beside them.</summary>
public sealed class TweakListPage : UserControl
{
    public enum Model { None, Keyboard, Mouse }
    private enum Show { All, Missing, Applied, Unavailable }

    private readonly Func<TweakDefinition, bool> _belongs;
    private readonly bool _everything;
    private readonly UniformGrid _grid = new() { Columns = 2, VerticalAlignment = VerticalAlignment.Top };
    /// <summary>Cards below the first screen, added in small steps after the page is on the screen.</summary>
    private readonly UniformGrid _below = new() { Columns = 2, VerticalAlignment = VerticalAlignment.Top };
    private readonly Queue<TweakDefinition> _waiting = new();
    private const int FirstScreen = 12;
    private readonly StackPanel _list = new() { Margin = new(24, 2, 10, 10) };
    private readonly ScrollViewer _scroll;
    private readonly TextBlock _empty = Ui.Muted("");
    private readonly Button _recommended;
    private readonly StackPanel _filters = new() { Orientation = Orientation.Horizontal, Margin = new(24, 0, 24, 10) };
    private Show _show;
    /// <summary>What belongs here, whatever the filter hides. Read again only when a device tweak appears or goes.</summary>
    private HashSet<string> _here = [];
    private readonly RowDefinition _stageRow = new() { Height = new(0) };

    public KeyboardStage? Keyboard { get; }
    public MouseStage? Mouse { get; }
    public KeyRepeatTest? RepeatTest { get; }
    public IReadOnlyList<TweakCard> Cards { get { AddWaiting(int.MaxValue); return _cards; } }
    public ScrollViewer Scroller => _scroll;
    private List<TweakCard> _cards = [];

    /// <param name="belongs">Which tweaks the page shows; null shows all of them, and can list the ones that do not fit this PC.</param>
    /// <param name="top">Optional tools above the cards (the internet tools on Network).</param>
    public TweakListPage(string title, Func<TweakDefinition, bool>? belongs, Model model = Model.None, UIElement? top = null)
    {
        _everything = belongs is null;
        _belongs = belongs ?? (_ => true);

        var header = new DockPanel { Margin = new(24, 12, 20, 8), LastChildFill = false, MinHeight = 36 };
        header.Children.Add(new TextBlock { Text = title, Style = Ui.St("H1"), VerticalAlignment = VerticalAlignment.Center });
        _recommended = Ui.Button("", () => Changes.Apply(Recommended()), "Primary");
        _recommended.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(_recommended, Dock.Right);
        header.Children.Add(_recommended);
        if (top is not null) _list.Children.Add(top);
        _list.Children.Add(_grid);
        _list.Children.Add(_below);
        _list.Children.Add(_empty);
        _scroll = new ScrollViewer { Content = _list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };

        var root = new Grid();
        root.RowDefinitions.Add(new() { Height = GridLength.Auto });
        root.RowDefinitions.Add(_stageRow);
        root.RowDefinitions.Add(new());
        root.ColumnDefinitions.Add(new());
        root.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        root.Children.Add(header);
        DockPanel.SetDock(_filters, Dock.Top);
        var list = new DockPanel { Children = { _filters, _scroll } };
        Grid.SetRow(list, 2);
        root.Children.Add(list);
        if (model == Model.Keyboard)
        {
            Keyboard = new KeyboardStage();
            RepeatTest = new KeyRepeatTest { Margin = new(0, 0, 16, 0) };
            DockPanel.SetDock(RepeatTest, Dock.Right);
            header.Children.Add(RepeatTest);
            var view = new Viewbox { Child = Keyboard, Margin = new(24, 0, 24, 12) };
            Grid.SetRow(view, 1);
            root.Children.Add(view);
            root.SizeChanged += (_, _) =>
            {
                // A drawing at the top, not the whole page: about a third of the height, the rest is for the cards.
                double whole = (root.ActualWidth - 48) * Keyboard.Height / Keyboard.Width;
                _stageRow.Height = new(Math.Min(whole, Math.Clamp((root.ActualHeight - 60) * 0.34, 170, 330)) + 12);
            };
        }
        else if (model == Model.Mouse)
        {
            Mouse = new MouseStage();
            var view = new Viewbox { Child = Mouse, Margin = new(0, 40, 16, 14), VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false };
            Grid.SetColumn(view, 1);
            Grid.SetRowSpan(view, 3);
            root.Children.Add(view);
            root.SizeChanged += (_, _) => view.Width = Math.Clamp(root.ActualWidth * 0.23, 160, 320);
        }
        Content = root;

        Changes.Changed += OnChanged;
        Loaded += (_, _) => Keyboard?.Enter(Share());
        Unloaded += (_, _) => { Changes.Changed -= OnChanged; Keyboard?.Clear(); };
        Build();
    }

    private List<string> Recommended() => Optimizer.Pending(Optimizer.Items(), Optimizer.Balanced).Select(i => i.Tweak).Where(_belongs).Select(t => t.Id).ToList();

    private double Share() => _here.Count == 0 ? 0 : _here.Count(AppState.Engine.IsApplied) / (double)_here.Count;

    /// <summary>It can be used on this PC, or it was applied before.</summary>
    public static bool Fits(TweakDefinition t) => AppState.Engine.IsApplied(t.Id)
        || AppState.Engine.Evaluate(t.Id).State is not (Compatibility.Unsupported or Compatibility.NotDetected);

    private bool Passes(TweakDefinition t) => _show switch
    {
        Show.Missing => !AppState.Engine.IsApplied(t.Id) && !AppState.Engine.IsInTargetState(t.Id),
        Show.Applied => AppState.Engine.IsApplied(t.Id) || AppState.Engine.IsInTargetState(t.Id),
        _ => true
    };

    private void BuildFilters()
    {
        _filters.Children.Clear();
        // A short page fits on the screen; there is nothing to look for.
        _filters.Visibility = _here.Count > 6 ? Visibility.Visible : Visibility.Collapsed;
        void Add(Show show, string text)
        {
            var b = Ui.Button(text, () => { _show = show; Build(); _scroll.ScrollToTop(); }, "Ghost");
            b.Padding = new(12, 4, 12, 5);
            b.FontSize = 12.5;
            b.Margin = new(0, 0, 4, 0);
            b.Background = _show == show ? Ui.Br("Raised") : System.Windows.Media.Brushes.Transparent;
            b.Foreground = Ui.Br(_show == show ? "Text" : "Muted");
            _filters.Children.Add(b);
        }
        Add(Show.All, L.S("All", "Todos"));
        Add(Show.Missing, L.S("Available", "Disponíveis"));
        Add(Show.Applied, L.S("Applied", "Aplicados"));
        if (_everything) Add(Show.Unavailable, L.S("Not available", "Indisponíveis"));
    }

    /// <summary>Scrolls to one card and marks it for a moment (from the search).</summary>
    public void Reveal(string id)
    {
        if (_show != Show.All) { _show = Show.All; Build(); }
        var card = Cards.FirstOrDefault(c => c.Tweak.Id == id);
        UpdateLayout();
        card?.PointOut();
    }

    private void Build()
    {
        foreach (var c in _cards) if (c.GearPanel is { } open) open.IsOpen = false;
        _grid.Children.Clear();
        _below.Children.Clear();
        _waiting.Clear();
        _cards = [];
        // The filter is read when it is chosen: a card that was just applied stays until the user looks again.
        // Recommended ones first; the order stays while the page is open, so a card never jumps away after a click.
        var pending = Recommended().ToHashSet();
        var mine = AppState.AllTweaks.Where(_belongs).ToList();
        var fits = mine.Where(Fits).ToList();
        _here = fits.Select(t => t.Id).ToHashSet();
        BuildFilters();
        var tweaks = (_show == Show.Unavailable ? mine.Except(fits) : fits.Where(Passes)).OrderByDescending(t => pending.Contains(t.Id));
        foreach (var t in _everything ? tweaks.ThenBy(t => L.T(t.Name), StringComparer.CurrentCulture) : tweaks.ThenBy(Rank)) _waiting.Enqueue(t);
        AddWaiting(FirstScreen);
        AddLater();
        UpdateHeader();
    }

    private void AddWaiting(int count)
    {
        for (; count > 0 && _waiting.TryDequeue(out var t); count--)
        {
            var c = new TweakCard(t);
            (_cards.Count < FirstScreen ? _grid : _below).Children.Add(c);
            _cards.Add(c);
            if (Keyboard is not null && c.GearPanel is { } gear) gear.Chosen += () => Keyboard.Play(c.Tweak.Id, true, Share());
        }
    }

    /// <summary>Below input and drawing in priority, so clicks and scrolling never wait for it.</summary>
    private void AddLater()
    {
        if (_waiting.Count > 0) Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, () => { AddWaiting(4); AddLater(); });
    }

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
        _empty.Text = _here.Count == 0 ? L.S("This PC has nothing to adjust here.", "Não há nada para ajustar aqui neste computador.")
            : _show == Show.Missing ? L.S("Nothing left to apply here.", "Não há mais opções disponíveis aqui.") : L.S("No option here yet.", "Nenhuma opção aqui ainda.");
        _empty.Visibility = _cards.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Cards are updated in place, so each one can show its own change.</summary>
    private void OnChanged()
    {
        // A device tweak can appear or go (a repair that is no longer needed).
        if (!_here.SetEquals(AppState.AllTweaks.Where(_belongs).Where(Fits).Select(t => t.Id))) Build();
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
