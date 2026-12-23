using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Ouroboros.App.Infrastructure;
using Ouroboros.App.Pages;
using Ouroboros.Core.Platform;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.App;

public partial class MainWindow : Window
{
    /// <param name="Tweaks">Which tweaks a page of cards shows. Also used for the counts in the menu.</param>
    private sealed record NavEntry(string Title, Func<UIElement> Create, string Group, Func<TweakDefinition, bool>? Tweaks = null);

    /// <summary>Groups of the side menu: key, glyph, Portuguese label.</summary>
    private static readonly (string Key, string Glyph, string Pt)[] Groups =
    [
        ("Home", "E80F", "Início"), ("System", "E770", "Sistema"), ("Speed", "E945", "Desempenho"),
        ("Devices", "E772", "Dispositivos"), ("Tools", "E90F", "Ferramentas"), ("Manage", "E912", "Gerenciar"),
    ];

    /// <summary>Improvements left per page (junk size on Cleanup), and per group while the group is closed.</summary>
    private readonly Dictionary<string, Border> _pills = [], _groupPills = [];
    private readonly Dictionary<string, Button> _rows = [];
    private readonly Dictionary<string, (Border Pages, RotateTransform Arrow)> _groups = [];
    private string? _open;

    private readonly List<NavEntry> _entries;
    private string? _page;

    /// <param name="placement">Where the window was last time; null opens it in the middle of the main screen.</param>
    public MainWindow(int[]? placement = null)
    {
        InitializeComponent();
        // Small or scaled screens (1366x768, 1080p at 150%): never open larger than the space above the taskbar.
        var area = SystemParameters.WorkArea;
        MinWidth = Math.Min(MinWidth, area.Width);
        MinHeight = Math.Min(MinHeight, area.Height);
        Width = Math.Min(Width, area.Width);
        Height = Math.Min(Height, area.Height);
        VersionText.Text = $"v{AppState.Version}";
        _entries =
        [
            new("Dashboard", () => new DashboardPage(Navigate), "Home"),
            new("Hardware", () => new HardwarePage(), "Home"),
            Cards("Windows", "System", t => t.Category == "Windows"),
            Cards("Privacy", "System", t => t.Category == "Privacy"),
            Cards("Visual Effects", "System", t => t.Category == "Visual Effects"),
            Cards("CPU & Power", "Speed", t => t.Category == "CPU & Power"),
            Cards("Gaming", "Speed", t => t.Category == "Gaming"),
            Cards("GPU", "Speed", t => t.Category == "GPU"),
            Cards("Display", "Speed", t => t.Category == "Display"),
            Cards("Storage & Memory", "Speed", t => t.Category == "Storage & Memory"),
            Cards("Keyboard", "Devices", t => t.Category == "Mouse & Keyboard" && !IsMouse(t), TweakListPage.Model.Keyboard),
            Cards("Mouse", "Devices", t => t.Category == "Mouse & Keyboard" && IsMouse(t), TweakListPage.Model.Mouse),
            Cards("USB & HID", "Devices", t => t.Category == "USB & HID"),
            new("Network", () => new TweakListPage("Network", t => t.Category == "Network", top: new NetworkPanel()), "Devices", t => t.Category == "Network"),
            new("Drivers", () => new DriversPage(), "Devices"),
            new("Cleanup", () => new CleanupPage(), "Tools"),
            new("Apps", () => new AppsPage(), "Tools"),
            new("Startup", () => new StartupPage(), "Tools"),
            new("Services", () => new ServicesPage(), "Tools"),
            new("Tweak Database", () => new TweakListPage("Tweak Database", null), "Manage"),
            new("Restore Center", () => new RestorePage(), "Manage"),
            new("Profiles", () => new ProfilesPage(), "Manage"),
            new("Settings", () => new SettingsPage(), "Manage"),
            new("Documentation", () => new DocsPage(), "Manage"),
        ];
        BuildNav();
        ElevationDot.Fill = Ui.Br(Elevation.IsElevated ? "Success" : "Warning");
        Changes.Changed += RefreshAlerts;
        Changes.Changed += RefreshPills;
        Changes.Changed += ShowRestartBar;
        Changes.RestartNeeded += () => { _later = false; ShowRestartBar(); };
        RestartNow.Click += (_, _) => Changes.RestartWindows();
        RestartLater.Click += (_, _) => { _later = true; ShowRestartBar(); };
        WatchKeyboardAndMouse();
        WatchSearch();
        WatchToast();
        SourceInitialized += (_, _) => { UseDarkTitleBar(); PutBack(placement); };
        Loaded += async (_, _) => await StartAsync();
        if (Environment.GetCommandLineArgs().Contains("--capture"))
        {
            // Developer capture renders off-screen so it never covers what the user is doing.
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = -30000;
            Height = 1500;   // tall enough to show whole pages
            ShowActivated = false;
            ShowInTaskbar = false;
        }
    }

    private static NavEntry Cards(string title, string group, Func<TweakDefinition, bool> belongs, TweakListPage.Model model = TweakListPage.Model.None) =>
        new(title, () => new TweakListPage(title, belongs, model), group, belongs);

    private static bool IsMouse(TweakDefinition t) => t.Id.StartsWith("input.mouse", StringComparison.Ordinal);

    // ---------- restart bar ----------

    private bool _later;

    private void ShowRestartBar()
    {
        int n = AppState.Engine is null ? 0 : Restarts.Count;
        if (n > 0)
            RestartText.Text = n == 1 ? L.S("Restart the PC to complete 1 change", "Reinicie o computador para concluir 1 alteração")
                : L.S($"Restart the PC to complete {n} changes", $"Reinicie o computador para concluir {n} alterações");
        RestartNow.Content = L.S("Restart now", "Reiniciar agora");
        RestartLater.Content = L.S("Later", "Mais tarde");
        Anim.Go(RestartBar, HeightProperty, n > 0 && !_later ? 48 : 0, 260);
    }

    // ---------- keyboard, mouse and side buttons ----------

    private readonly List<string> _visited = [];
    private int _at = -1;

    /// <summary>The side buttons go back and forward through the visited pages; the keyboard and mouse pages mirror the real devices.</summary>
    private void WatchKeyboardAndMouse()
    {
        TweakListPage? page() => Host.Content as TweakListPage;
        PreviewKeyDown += (_, e) => { if (!SearchBox.IsKeyboardFocused) page()?.RealKey(e, true); };   // typing a search is not a keyboard test
        PreviewKeyUp += (_, e) => page()?.RealKey(e, false);
        PreviewMouseDown += (_, e) => page()?.RealButton(e.ChangedButton, true);
        PreviewMouseUp += (_, e) =>
        {
            page()?.RealButton(e.ChangedButton, false);
            if (e.ChangedButton is not (MouseButton.XButton1 or MouseButton.XButton2)) return;
            GoThroughHistory(e.ChangedButton == MouseButton.XButton1 ? -1 : 1);
            e.Handled = true;
        };
        PreviewMouseWheel += (_, e) => page()?.RealWheel(e.Delta);
        MouseLeave += (_, _) => page()?.Mouse?.ReleaseAll();
        Deactivated += (_, _) => page()?.ReleaseAll();
    }

    private void GoThroughHistory(int step)
    {
        int i = _at + step;
        if (i < 0 || i >= _visited.Count) return;
        _at = i;
        Show(_visited[i]);
    }

    /// <summary>Switches the interface language, saves it, and rebuilds the menu and the open page.</summary>
    public void SetLanguage(string code)
    {
        if ((code == "pt") == L.Pt && AppState.Settings.Language == code) return;
        L.Pt = code == "pt";
        AppState.Settings.Language = code;
        AppState.SaveSettings();
        BuildNav();
        RefreshAlerts();
        ShowRestartBar();
        HideToast();
        UpdateTray();
        if (_page is not null) Show(_page);
    }

    private void BuildNav()
    {
        Nav.Children.Clear();
        _pills.Clear();
        _groupPills.Clear();
        _rows.Clear();
        _groups.Clear();
        foreach (var (key, glyph, pt) in Groups)
        {
            var arrow = new RotateTransform();
            var chevron = new TextBlock { Text = "\uE70D", FontFamily = Ui.IconFont, FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0), RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = arrow };
            var name = L.S(key == "Speed" ? "Performance" : key, pt);
            var head = Row(((char)Convert.ToInt32(glyph, 16)).ToString(), name, 17, _groupPills[key] = Pill(), chevron);
            head.FontSize = 14;
            head.Height = 38;
            head.Padding = new Thickness(12, 0, 12, 0);
            head.Click += (_, _) =>
            {
                if (_page is null || GroupOf(_page) != key) Navigate(_entries.First(x => x.Group == key).Title);
                else Open(_open == key ? null : key);
                LeaveRow();
            };
            var pages = new StackPanel();
            foreach (var e in _entries.Where(x => x.Group == key))
            {
                var row = _rows[e.Title] = Row(Ui.Glyph(e.Title), L.T(e.Title), 14.5, _pills[e.Title] = Pill());
                row.Height = PageRow - 2;
                row.Margin = new Thickness(0, 0, 0, 2);
                row.FontSize = 13.5;
                row.Padding = new Thickness(20, 0, 10, 0);
                row.Click += (_, _) => { if (_page != e.Title) Navigate(e.Title); LeaveRow(); };
                Pinnable(row, e.Title);
                pages.Children.Add(row);
            }
            var box = new Border { Child = pages, ClipToBounds = true, Height = 0, Visibility = Visibility.Collapsed };
            box.SizeChanged += (_, _) => { if (_page is not null && GroupOf(_page) == key && !_pinned.ContainsKey(_page)) _rows[_page].BringIntoView(); };
            _groups[key] = (box, arrow);
            Nav.Children.Add(head);
            Nav.Children.Add(box);
        }
        BuildPinned();
        SearchBox.Text = "";
        SearchHint.Text = L.S("Search (Ctrl+F)", "Buscar (Ctrl+F)");
        _open = null;
        if (_page is not null) Mark(_page);
        ElevationBadge.ToolTip = L.T(Elevation.IsElevated ? "Running as administrator" : "Limited mode (no admin rights)");
        LangSwitch.Children.Clear();
        foreach (var (code, label) in new[] { ("en", "EN"), ("pt", "PT") })
        {
            var on = (code == "pt") == L.Pt;
            var b = new Button
            {
                Content = label, Style = (Style)FindResource("Ghost"), Padding = new Thickness(10, 5, 10, 6), FontSize = 12.5, Margin = new Thickness(0, 0, 4, 0),
                Foreground = Ui.Br(on ? "Text" : "Faint"), Background = on ? Ui.Br("Raised") : Brushes.Transparent,
                ToolTip = code == "pt" ? "Português (Brasil)" : "English"
            };
            b.Click += (_, _) => SetLanguage(code);
            LangSwitch.Children.Add(b);
        }
        RefreshPills();
    }

    private string GroupOf(string title) => _entries.First(e => e.Title == title).Group;

    private const double PageRow = 34;

    private static Button Row(string glyph, string name, double iconSize, params UIElement[] right)
    {
        var line = new DockPanel();
        for (int i = right.Length - 1; i >= 0; i--)
        {
            DockPanel.SetDock(right[i], Dock.Right);
            line.Children.Add(right[i]);
        }
        var icon = new TextBlock { Text = glyph, FontFamily = Ui.IconFont, FontSize = iconSize, Width = 27, VerticalAlignment = VerticalAlignment.Center };
        var text = new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        line.Children.Add(icon);
        line.Children.Add(text);
        var row = new Button { Content = line, Style = Ui.St("NavRow") };
        foreach (var t in right.OfType<TextBlock>().Append(icon).Append(text)) t.SetBinding(TextBlock.ForegroundProperty, new System.Windows.Data.Binding(nameof(Foreground)) { Source = row });
        System.Windows.Automation.AutomationProperties.SetName(row, name);
        return row;
    }

    /// <summary>After a mouse click the row gives up the focus, or Space and Enter would press it again on the keyboard page.</summary>
    private void LeaveRow() { if (InputManager.Current.MostRecentInputDevice is MouseDevice) Focus(); }

    private static Border Pill() => new()
    {
        CornerRadius = new CornerRadius(9), Padding = new Thickness(7, 1, 7, 2), Background = Ui.Tint("Warning", 0x2A), Visibility = Visibility.Collapsed, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0),
        Child = new TextBlock { FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = Ui.Br("Warning") }
    };

    /// <summary>Highlights the open page and unfolds its group.</summary>
    private void Mark(string title)
    {
        foreach (var (t, row) in _rows.Concat(_pinned)) row.Tag = t == title ? "on" : null;
        Open(GroupOf(title));
        if (!_pinned.ContainsKey(title)) _rows[title].BringIntoView();
    }

    /// <summary>One group is unfolded at a time; null folds them all.</summary>
    private void Open(string? group)
    {
        if (_open == group) return;
        if (_open is not null) Fold(_groups[_open], 0);
        _open = group;
        if (group is not null) Fold(_groups[group], _entries.Count(e => e.Group == group) * PageRow + 8);
        RefreshPills();

        static void Fold((Border Pages, RotateTransform Arrow) g, double height)
        {
            // Hidden rows must not be reachable with the Tab key.
            g.Pages.IsEnabled = height > 0;
            g.Pages.Visibility = Visibility.Visible;
            Anim.Go(g.Pages, HeightProperty, height, 200);
            Anim.Go(g.Arrow, RotateTransform.AngleProperty, height > 0 ? 180 : 0, 200);
        }
    }

    private void RefreshPills()
    {
        if (AppState.Engine is null) return;
        var pending = Optimizer.Pending(Optimizer.Items(), Optimizer.Balanced);
        var counts = _entries.Where(e => e.Tweaks is not null).ToDictionary(e => e.Title, e => pending.Count(i => e.Tweaks!(i.Tweak)));
        foreach (var (title, pill) in _pills)
        {
            if (title == "Cleanup") continue;
            var n = counts.GetValueOrDefault(title);
            ((TextBlock)pill.Child).Text = n.ToString();
            pill.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
            pill.ToolTip = L.S($"{n} recommended improvement(s)", $"{n} melhoria(s) recomendada(s)");
        }
        foreach (var (group, pill) in _groupPills)
        {
            var n = _entries.Where(e => e.Group == group).Sum(e => counts.GetValueOrDefault(e.Title));
            ((TextBlock)pill.Child).Text = n.ToString();
            pill.Visibility = n > 0 && group != _open ? Visibility.Visible : Visibility.Collapsed;
            pill.ToolTip = L.S($"{n} recommended improvement(s)", $"{n} melhoria(s) recomendada(s)");
        }
        _ = JunkPillAsync();
    }

    private async Task JunkPillAsync()
    {
        var bytes = JunkScanner.JunkBytes(await JunkScanner.Results);
        if (!_pills.TryGetValue("Cleanup", out var pill)) return;
        ((TextBlock)pill.Child).Text = JunkScanner.Size(bytes);
        pill.Visibility = bytes > 100L << 20 ? Visibility.Visible : Visibility.Collapsed;
        pill.ToolTip = L.S("Junk files you can delete", "Arquivos inúteis que você pode apagar");
    }

    private async Task StartAsync()
    {
        var args = Environment.GetCommandLineArgs();
        var cap = Array.IndexOf(args, "--capture");
        bool capture = cap > 0 && cap + 1 < args.Length;
        var init = Task.Run(AppState.Initialize);
        try { await init; }
        catch (Exception e)
        {
            AppState.Log("init failed: " + e);
            // Details are in the log. Without admin rights, offer the one fix that usually works.
            if (!Elevation.IsElevated)
            {
                if (Dialog.Confirm("OUROBOROS could not start", "", L.S("Restart as administrator", "Reiniciar como administrador")))
                    Changes.RestartElevated();
            }
            else Dialog.Info("OUROBOROS could not start", e.Message);
            Quit();
            return;
        }
        Intro.Visibility = Visibility.Collapsed;
        if (capture) { await CaptureAsync(args[cap + 1]); return; }
        RefreshAlerts();
        RefreshPills();
        ShowRestartBar();
        UpdateTray();
        var last = AppState.Settings.LastPage;
        Navigate(_entries.Any(e => e.Title == last) ? last! : "Dashboard");
        if (AppState.Settings.Welcoming) ShowWelcome();
        else CheckJournal();
    }

    /// <summary>Developer option: renders every page to PNG (README screenshots, visual checks). Read-only.</summary>
    private async Task CaptureAsync(string dir)
    {
        System.IO.Directory.CreateDirectory(dir);
        if (L.Pt) System.IO.File.WriteAllLines(System.IO.Path.Combine(dir, "_untranslated.txt"), Untranslated());
        RefreshAlerts();
        RefreshPills();
        await JunkScanner.Results;
        foreach (var e in _entries)
        {
            Navigate(e.Title);
            if (Host.Content is ProfilesPage profiles)
            {
                // Every group of the preview: all tweaks of this version, plus one that does not exist.
                var sample = System.IO.Path.Combine(dir, "sample.ouroboros.json");
                Ouroboros.Core.Engine.ProfileService.Save(new() { Format = 1, Tweaks = [.. AppState.Database.Select(t => t.Id), "unknown.sample"] }, sample);
                profiles.Show(sample);
            }
            await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            await Task.Delay(400);
            var content = (FrameworkElement)Content;
            var dpi = VisualTreeHelper.GetDpi(this);
            var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap(
                (int)(content.ActualWidth * dpi.DpiScaleX), (int)(content.ActualHeight * dpi.DpiScaleY), dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
            bmp.Render(content);
            var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
            enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
            System.IO.File.AppendAllLines(System.IO.Path.Combine(dir, "_texts.txt"), VisibleTexts(content).Select(t => $"{e.Title}\t{t.Replace('\n', ' ')}"));
            using var fs = System.IO.File.Create(System.IO.Path.Combine(dir, $"{e.Title.Replace(" ", "").Replace("&", "and")}.png"));
            enc.Save(fs);
        }
        Quit();
    }

    /// <summary>Capture helper: texts that can reach a dialog or a details panel and still come out in English.</summary>
    private static IEnumerable<string> Untranslated()
    {
        var texts = AppState.AllTweaks.SelectMany(t => new[] { t.Name, t.Summary, t.Description, t.Technical, t.SideEffects, t.Benefits, t.Drawbacks, t.SecurityWarning ?? "", t.Lab ?? "", t.AntiCheatNote ?? "" })
            .Concat(Ouroboros.Core.Cleanup.CleanupEngine.Categories.SelectMany(c => new[] { c.Name, c.Contains, c.WhyItExists, c.AfterDeletion }))
            .Concat(Ouroboros.Core.Services.ServiceManager.List(AppState.System, new HashSet<string>()).Where(r => r.Info.Required == "Optional")
                .SelectMany(r => new[] { r.Info.Purpose, r.Info.SideEffects }))
            .Concat([
                "\"Service BcastDVRUserService: Disabled\" was not applied: The parameter is incorrect. All changes were rolled back."]);
        var en = new System.Text.RegularExpressions.Regex(@"\b(the|and|is|are|to|of|your|when|this|with|not|only|for)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return texts.Where(t => !string.IsNullOrWhiteSpace(t)).Distinct().Select(L.T).Where(t => en.IsMatch(t));
    }

    /// <summary>Capture helper: every text on screen, to find strings that are still untranslated.</summary>
    private static IEnumerable<string> VisibleTexts(DependencyObject root)
    {
        if (root is TextBlock tb && !string.IsNullOrWhiteSpace(tb.Text)) yield return tb.Text;
        if (root is FrameworkElement { ToolTip: string tip } && !string.IsNullOrWhiteSpace(tip)) yield return "[tip] " + tip;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var t in VisibleTexts(VisualTreeHelper.GetChild(root, i))) yield return t;
    }

    /// <summary>Spec 0.11: an unfinished journal means a change was interrupted. Tell the user and offer to undo it.</summary>
    private void CheckJournal()
    {
        var j = AppState.Engine.PendingJournal;
        if (j is null) return;
        var name = AppState.Engine.TryGet(j.Subject)?.Name ?? j.Subject;
        var when = j.StartedUtc.ToLocalTime().ToString("g", L.Culture);
        var restore = Dialog.Confirm("An earlier change was interrupted",
            L.S($"OUROBOROS was stopped while it was changing \"{name}\" ({when}), for example by a crash or power loss.",
                $"O OUROBOROS foi interrompido enquanto alterava \"{L.T(name)}\" ({when}), por exemplo por um travamento ou queda de energia.") +
            "\n\nRestore the original values that were recorded before that change?", "Restore originals");
        if (!restore) return;
        if (!Changes.EnsureAdmin(true)) return;
        Dialog.Info("Recovery", AppState.Engine.RecoverJournal() ?? "Nothing to recover.");
    }

    public void Navigate(string title)
    {
        if (title != _page)
        {
            _visited.RemoveRange(_at + 1, _visited.Count - _at - 1);
            _visited.Add(title);
            _at = _visited.Count - 1;
        }
        Show(title);
    }

    private void Show(string title)
    {
        var entry = _entries.First(e => e.Title == title);
        _page = AppState.Settings.LastPage = title;
        Mark(title);
        RefreshPills();
        try
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Host.Content = entry.Create();
            AppState.Log($"page {title} built in {sw.ElapsedMilliseconds} ms");
            // The same short transition for every page.
            if (Anim.Enabled)
            {
                Host.BeginAnimation(OpacityProperty, Anim.To(1, 160, from: 0));
                HostShift.BeginAnimation(TranslateTransform.YProperty, Anim.To(0, 200, from: 12));
            }
        }
        catch (Exception ex)
        {
            AppState.Log($"page {entry.Title} failed: {ex}");
            Host.Content = new TextBlock { Text = $"This page could not be loaded: {ex.Message}", Margin = new Thickness(28) };
        }
    }

    private void RefreshAlerts()
    {
        Alerts.Children.Clear();
        if (AppState.Engine is null) return;
        if (!Elevation.IsSupportedPlatform)
            Alerts.Children.Add(Ui.Alert("Unsupported system: OUROBOROS supports 64-bit (x64) Windows 10 and 11 only. No changes will be made.", "Danger"));
        if (SignedInUser.Name is { } user)
            Alerts.Children.Add(SignedInUser.Sid is not null
                ? Ui.Alert(L.S($"OUROBOROS runs with the administrator account {Environment.UserName}. Settings that belong to one person (mouse, Start menu, privacy) change for {user}, after signing out. Cleanup only covers {Environment.UserName}.",
                    $"O OUROBOROS está usando a conta de administrador {Environment.UserName}. Ajustes de cada pessoa (mouse, menu Iniciar, privacidade) mudam para {user}, depois de sair da conta. A limpeza só cobre {Environment.UserName}."), "Muted")
                : Ui.Alert(L.S($"You are signed in as {user}, but OUROBOROS runs as {Environment.UserName}. Settings that belong to one user (mouse, Start menu, privacy) will change only for {Environment.UserName}.",
                    $"Você entrou como {user}, mas o OUROBOROS roda como {Environment.UserName}. Ajustes de cada usuário (mouse, menu Iniciar, privacidade) só vão mudar para {Environment.UserName}."), "Warning"));
        var reverted = AppState.Engine.FindReverted();
        if (reverted.Count > 0)
        {
            var names = string.Join(", ", reverted.Select(t => t.Name).Take(4)) + (reverted.Count > 4 ? $" and {reverted.Count - 4} more" : "");
            Alerts.Children.Add(Ui.Alert($"Reverted by Windows — reapply? {names}. Review them in the Restore Center.", "Warning",
                ("Open Restore Center", () => Navigate("Restore Center"))));
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    private void UseDarkTitleBar()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        int on = 1;
        if (DwmSetWindowAttribute(hwnd, 20, ref on, sizeof(int)) != 0) DwmSetWindowAttribute(hwnd, 19, ref on, sizeof(int)); // pre-20H1 id
    }
}
