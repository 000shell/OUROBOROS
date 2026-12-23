using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Ouroboros.App.Infrastructure;
using Ouroboros.App.Pages;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.App;

/// <summary>Everyday comfort of the window: search, pinned pages, undo message, first run, place on screen and the icon next to the clock.</summary>
public partial class MainWindow
{
    // ---------- search ----------

    /// <summary>Everyday words that do not appear in the page name.</summary>
    private static readonly Dictionary<string, string> Words = new()
    {
        ["Cleanup"] = "limpar lixo cache temp junk clean", ["Network"] = "internet ping dns wifi lag", ["Restore Center"] = "desfazer reverter voltar undo revert",
        ["Apps"] = "desinstalar remover uninstall", ["Startup"] = "iniciar boot", ["Settings"] = "idioma animacao language icone relogio tray",
        ["Drivers"] = "atualizar update", ["Hardware"] = "pc memoria processador placa", ["Profiles"] = "salvar importar exportar save export",
    };

    private static string Plain(string s) => string.Concat(s.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)).ToLowerInvariant();

    private void WatchSearch()
    {
        SearchBox.TextChanged += (_, _) => Search();
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.F || Keyboard.Modifiers != ModifierKeys.Control || WelcomeHost.IsVisible) return;
            SearchBox.Focus();
            SearchBox.SelectAll();
            e.Handled = true;
        };
        SearchBox.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { SearchBox.Text = ""; Focus(); }
            else if (e.Key == Key.Down) Found.Children.OfType<Button>().FirstOrDefault()?.Focus();
            else if (e.Key == Key.Enter) Found.Children.OfType<Button>().FirstOrDefault()?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            else return;
            e.Handled = true;
        };
    }

    private void Search()
    {
        var words = Plain(SearchBox.Text).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        SearchHint.Visibility = SearchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden;
        Menu.Visibility = words.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        Found.Visibility = words.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        Found.Children.Clear();
        if (words.Length == 0 || AppState.Engine is null) return;

        // 0 = the name starts with it, 1 = in the name, 2 = only in the other words; null = not found.
        int? Rank(string name, string rest)
        {
            var n = Plain(name);
            if (words.All(n.Contains)) return n.StartsWith(words[0], StringComparison.Ordinal) ? 0 : 1;
            var all = n + " " + Plain(rest);
            return words.All(all.Contains) ? 2 : null;
        }

        var hits = new List<(int Rank, string Name, string Place, string Glyph, string Page, string? Tweak)>();
        foreach (var e in _entries)
            if (Rank(L.T(e.Title), e.Title + " " + Words.GetValueOrDefault(e.Title)) is { } r)
                hits.Add((r, L.T(e.Title), L.S("Page", "Página"), Ui.Glyph(e.Title), e.Title, null));
        foreach (var t in AppState.AllTweaks)
        {
            if (Rank(L.T(t.Name), $"{t.Name} {t.Summary} {L.T(t.Summary)} {t.TechnicalName}") is not { } r) continue;
            if (_entries.FirstOrDefault(e => e.Tweaks?.Invoke(t) == true) is not { } page || !TweakListPage.Fits(t)) continue;
            hits.Add((r, L.T(t.Name), L.T(page.Title), ((char)Convert.ToInt32(Ui.TweakGlyph(t), 16)).ToString(), page.Title, t.Id));
        }
        foreach (var h in hits.OrderBy(h => h.Rank).ThenBy(h => h.Tweak is not null).ThenBy(h => h.Name, StringComparer.CurrentCulture).Take(30))
        {
            var text = new StackPanel
            {
                Children =
                {
                    new TextBlock { Text = h.Name, FontSize = 13, TextWrapping = TextWrapping.Wrap, Foreground = Ui.Br("Text") },
                    new TextBlock { Text = h.Place, FontSize = 11.5, FontWeight = FontWeights.Normal, Foreground = Ui.Br("Muted") }
                }
            };
            var icon = new TextBlock { Text = h.Glyph, FontFamily = Ui.IconFont, FontSize = 14.5, Width = 27, Foreground = Ui.Br("Muted"), VerticalAlignment = VerticalAlignment.Center };
            var row = new Button { Content = new DockPanel { Children = { icon, text } }, Style = Ui.St("NavRow"), Padding = new Thickness(12, 7, 8, 8), Margin = new Thickness(0, 0, 0, 2) };
            System.Windows.Automation.AutomationProperties.SetName(row, $"{h.Name}, {h.Place}");
            row.Click += (_, _) =>
            {
                SearchBox.Text = "";
                Focus();
                if (_page != h.Page) Navigate(h.Page);
                if (h.Tweak is not null) (Host.Content as TweakListPage)?.Reveal(h.Tweak);
            };
            Found.Children.Add(row);
        }
        if (hits.Count == 0) Found.Children.Add(new TextBlock { Text = L.S("Nothing found.", "Nada encontrado."), Style = Ui.St("MutedText"), Margin = new Thickness(12, 6, 8, 0) });
        NavScroll.ScrollToTop();
    }

    // ---------- pinned pages ----------

    private readonly Dictionary<string, Button> _pinned = [];

    /// <summary>A pin that shows while the pointer is on the row, and the same command in the right-click menu.</summary>
    private void Pinnable(Button row, string title)
    {
        var line = (DockPanel)row.Content;
        var on = AppState.Settings.Favorites.Contains(title);
        var label = on ? L.S("Unpin", "Desafixar") : L.S("Pin to the top", "Fixar no topo");
        var pin = new Border
        {
            Width = 24, Height = 24, CornerRadius = new CornerRadius(6), Background = System.Windows.Media.Brushes.Transparent, ToolTip = label, Visibility = Visibility.Collapsed, Margin = new Thickness(2, 0, -4, 0),
            Child = new TextBlock { Text = on ? "\uE77A" : "\uE718", FontFamily = Ui.IconFont, FontSize = 13, Foreground = Ui.Br("Muted"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        };
        DockPanel.SetDock(pin, Dock.Right);
        var count = line.Children.OfType<Border>().FirstOrDefault();   // the pin takes its place, so the name keeps its room
        line.Children.Insert(0, pin);
        // Handled on the way down, so the row below is not pressed.
        pin.MouseLeftButtonDown += (_, e) => { e.Handled = true; TogglePin(title); };
        pin.MouseEnter += (_, _) => ((TextBlock)pin.Child).Foreground = Ui.Br("AccentHover");
        pin.MouseLeave += (_, _) => ((TextBlock)pin.Child).Foreground = Ui.Br("Muted");
        row.MouseEnter += (_, _) => { pin.Visibility = Visibility.Visible; if (count is not null) count.MaxWidth = 0; };
        row.MouseLeave += (_, _) => { pin.Visibility = Visibility.Collapsed; if (count is not null) count.MaxWidth = double.PositiveInfinity; };
        var item = new MenuItem { Header = label };
        item.Click += (_, _) => TogglePin(title);
        row.ContextMenu = new ContextMenu { Items = { item } };
    }

    private void TogglePin(string title)
    {
        var list = AppState.Settings.Favorites;
        if (!list.Remove(title)) list.Add(title);
        AppState.SaveSettings();
        BuildNav();
    }

    private void BuildPinned()
    {
        Pinned.Children.Clear();
        _pinned.Clear();
        var titles = AppState.Settings.Favorites.Where(t => _entries.Any(e => e.Title == t)).ToList();
        if (titles.Count == 0) return;
        Pinned.Children.Add(new TextBlock { Text = L.S("Favorites", "Favoritos"), FontSize = 11.5, Foreground = Ui.Br("Faint"), Margin = new Thickness(12, 0, 0, 4) });
        foreach (var title in titles)
        {
            var row = _pinned[title] = Row(Ui.Glyph(title), L.T(title), 14.5);
            row.FontSize = 13.5;
            row.Height = PageRow - 2;
            row.Margin = new Thickness(0, 0, 0, 2);
            row.Padding = new Thickness(12, 0, 10, 0);
            row.Click += (_, _) => { if (_page != title) Navigate(title); LeaveRow(); };
            Pinnable(row, title);
            Pinned.Children.Add(row);
        }
        Pinned.Children.Add(new Border { Height = 1, Background = Ui.Br("Line"), Margin = new Thickness(12, 8, 12, 8) });
    }

    // ---------- undo message ----------

    private readonly DispatcherTimer _toastTime = new() { Interval = TimeSpan.FromSeconds(6) };
    private Action? _undo;

    private void WatchToast()
    {
        Changes.Changed += HideToast;   // anything newer makes the offer out of date
        Changes.Applied += (text, undo) =>
        {
            _undo = undo;
            ToastText.Text = text;
            ToastUndo.Content = L.S("Undo", "Desfazer");
            Toast.Visibility = Visibility.Visible;
            Anim.Enter(Toast, ms: 260);
            _toastTime.Stop();
            _toastTime.Start();
        };
        ToastUndo.Click += (_, _) => { var undo = _undo; HideToast(); undo?.Invoke(); };
        _toastTime.Tick += (_, _) => { if (!Toast.IsMouseOver && !ToastUndo.IsKeyboardFocused) HideToast(); };
    }

    private void HideToast()
    {
        _toastTime.Stop();
        _undo = null;
        Toast.Visibility = Visibility.Collapsed;
    }

    // ---------- first run ----------

    private void ShowWelcome()
    {
        WelcomeHost.Visibility = Visibility.Visible;
        Sidebar.IsEnabled = Main.IsEnabled = false;   // the Tab key stays in the welcome screens
        WelcomeHost.Content = new Welcome(SetLanguage, level =>
        {
            WelcomeHost.Visibility = Visibility.Collapsed;
            WelcomeHost.Content = null;
            Sidebar.IsEnabled = Main.IsEnabled = true;
            AppState.Settings.Welcoming = false;
            AppState.SaveSettings();
            if (level is { } l) Changes.Apply(Optimizer.Pending(Optimizer.Items(), l).Select(i => i.Tweak.Id).ToList());
        });
    }

    // ---------- place on screen ----------

    [DllImport("user32.dll")] private static extern bool GetWindowPlacement(IntPtr h, int[] placement);
    [DllImport("user32.dll")] private static extern bool SetWindowPlacement(IntPtr h, int[] placement);

    /// <summary>Length, flags, state, minimized x/y, maximized x/y, left, top, right, bottom.</summary>
    private const int PlacementInts = 11, State = 2, Normal = 1, Maximized = 3;

    /// <summary>Windows itself moves the window back into view when that monitor is gone.</summary>
    private void PutBack(int[]? placement)
    {
        if (placement is not { Length: PlacementInts } || placement[9] - placement[7] < 300 || placement[10] - placement[8] < 200) return;
        placement[0] = PlacementInts * sizeof(int);
        placement[1] = 0;
        if (placement[State] != Maximized) placement[State] = Normal;
        SetWindowPlacement(new WindowInteropHelper(this).Handle, placement);
    }

    private void Remember()
    {
        if (AppState.Engine is null || Environment.GetCommandLineArgs().Contains("--capture")) return;
        var p = new int[PlacementInts];
        p[0] = PlacementInts * sizeof(int);
        if (GetWindowPlacement(new WindowInteropHelper(this).Handle, p)) AppState.Settings.Window = p;
        try { AppState.SaveSettings(); }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException) { AppState.Log("settings not saved: " + e.Message); }
    }

    // ---------- icon next to the clock ----------

    private Tray? _tray;
    private bool _quit;

    /// <summary>Shows or removes the icon, following the setting.</summary>
    public void UpdateTray()
    {
        _tray?.Dispose();
        _tray = AppState.Settings.TrayIcon && !_quit ? new Tray(this) : null;
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        base.OnClosing(e);
        if (e.Cancel) return;
        if (IsVisible) Remember();
        if (_tray is null || _quit) { _tray?.Dispose(); return; }
        e.Cancel = true;
        Hide();
        HideToast();
        Host.Content = null;   // the page is built again when the window comes back
        GC.Collect();
    }

    /// <summary>Brings the window back, from the clock or from a second start.</summary>
    public void Reopen(string? page = null)
    {
        if (AppState.Engine is null) { Activate(); return; }
        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        if (page is not null && page != _page) Navigate(page);
        else if (Host.Content is null) Show(_page ?? "Dashboard");
        Activate();
    }

    public void Quit()
    {
        _quit = true;
        Close();
    }
}
