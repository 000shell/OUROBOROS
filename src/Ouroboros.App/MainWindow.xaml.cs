using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Ouroboros.App.Infrastructure;
using Ouroboros.App.Pages;
using Ouroboros.Core.Platform;

namespace Ouroboros.App;

public partial class MainWindow : Window
{
    private sealed record NavEntry(string Title, Func<UIElement> Create, string Group);

    /// <summary>Rail groups: key, glyph, Portuguese label. Each group opens as a row of illustrated tabs.</summary>
    private static readonly (string Key, string Glyph, string Pt)[] Groups =
    [
        ("Home", "E80F", "Início"), ("System", "E770", "Sistema"), ("Speed", "E945", "Desempenho"),
        ("Devices", "E772", "Dispositivos"), ("Tools", "E90F", "Ferramentas"), ("Manage", "E912", "Gerenciar"),
    ];

    /// <summary>Count pills on the tabs of the open group: improvements left per page, junk size on Cleanup.</summary>
    private readonly Dictionary<string, Border> _pills = [];
    /// <summary>Count dots on the rail icons, per group.</summary>
    private readonly Dictionary<string, Border> _groupDots = [];

    private readonly List<NavEntry> _entries;
    private string? _page;
    private bool _syncing;

    public MainWindow()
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
            new("Windows", () => new TweakListPage("Windows", "Debloat, Copilot and optional Windows features.", ["Windows"]), "System"),
            new("Privacy", () => new TweakListPage("Privacy", "Telemetry and personalization.", ["Privacy"]), "System"),
            new("Visual Effects", () => new TweakListPage("Visual Effects", "Animations, transparency and shadows.", ["Visual Effects"]), "System"),
            new("CPU & Power", () => new TweakListPage("CPU & Power", "Scheduler and power behavior.", ["CPU & Power"]), "Speed"),
            new("Gaming", () => new TweakListPage("Gaming", "Windows features that run alongside games.", ["Gaming"]), "Speed"),
            new("GPU", () => new TweakListPage("GPU", "Graphics scheduling and NVIDIA driver settings.", ["GPU"], Notes.Gpu), "Speed"),
            new("Display", () => new TweakListPage("Display", "Refresh rate of each display.", ["Display"], Notes.Display), "Speed"),
            new("Storage & Memory", () => new TweakListPage("Storage & Memory", "File system and memory behavior.", ["Storage & Memory"]), "Speed"),
            new("Mouse & Keyboard", () => new TweakListPage("Mouse & Keyboard", "Pointer, key repeat and accessibility shortcuts.", ["Mouse & Keyboard"], Notes.Input), "Devices"),
            new("USB & HID", () => new TweakListPage("USB & HID", "USB power management.", ["USB & HID"], Notes.Usb), "Devices"),
            new("Network", () => new TweakListPage("Network", "Find the cause of lag, measure before and after, and adjust the network card.", ["Network"], Notes.Network, new NetworkPanel()), "Devices"),
            new("Drivers", () => new DriversPage(), "Devices"),
            new("Cleanup", () => new CleanupPage(), "Tools"),
            new("Apps", () => new AppsPage(), "Tools"),
            new("Startup", () => new StartupPage(), "Tools"),
            new("Services", () => new ServicesPage(), "Tools"),
            new("Tweak Database", () => new TweakListPage("Tweak Database", "Every optimization OUROBOROS knows.", null), "Manage"),
            new("Restore Center", () => new RestorePage(), "Manage"),
            new("Profiles", () => new ProfilesPage(), "Manage"),
            new("Settings", () => new SettingsPage(), "Manage"),
            new("Documentation", () => new DocsPage(), "Manage"),
        ];
        BuildNav();
        ElevationDot.Fill = Ui.Br(Elevation.IsElevated ? "Success" : "Warning");
        Changes.Changed += RefreshAlerts;
        Changes.Changed += RefreshPills;
        SourceInitialized += (_, _) => UseDarkTitleBar();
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

    /// <summary>Switches the interface language, saves it, and rebuilds the menu and the open page.</summary>
    public void SetLanguage(string code)
    {
        if ((code == "pt") == L.Pt && AppState.Settings.Language == code) return;
        L.Pt = code == "pt";
        AppState.Settings.Language = code;
        AppState.SaveSettings();
        BuildNav();
        RefreshAlerts();
        if (_page is not null) Navigate(_page);
    }

    private void BuildNav()
    {
        _syncing = true;
        Nav.Items.Clear();
        _groupDots.Clear();
        foreach (var (key, glyph, pt) in Groups)
            Nav.Items.Add(new ListBoxItem { Content = RailContent(key, glyph, pt), Tag = key, Style = (Style)FindResource("NavItem"), ToolTip = L.S(key == "Speed" ? "Performance" : key, pt) });
        if (_page is not null) SelectGroup(GroupOf(_page));
        _syncing = false;
        ElevationText.Text = L.T(Elevation.IsElevated ? "Running as administrator" : "Limited mode (no admin rights)");
        ElevationBadge.ToolTip = ElevationText.Text;
        LangSwitch.Children.Clear();
        foreach (var (code, label) in new[] { ("en", "EN"), ("pt", "PT") })
        {
            var on = (code == "pt") == L.Pt;
            var b = new Button
            {
                Content = label, Style = (Style)FindResource("Ghost"), Padding = new Thickness(8, 3, 8, 3), FontSize = 11, Margin = new Thickness(0, 2, 0, 0),
                Foreground = Ui.Br(on ? "Text" : "Faint"), Background = on ? Ui.Br("Raised") : Brushes.Transparent,
                ToolTip = code == "pt" ? "Português (Brasil)" : "English"
            };
            b.Click += (_, _) => SetLanguage(code);
            LangSwitch.Children.Add(b);
        }
        if (_page is not null) ShowTabs(GroupOf(_page));
        RefreshPills();
    }

    private string GroupOf(string title) => _entries.First(e => e.Title == title).Group;

    private void SelectGroup(string group)
    {
        var was = _syncing;
        _syncing = true;
        Nav.SelectedItem = Nav.Items.Cast<ListBoxItem>().First(i => (string)i.Tag == group);
        _syncing = was;
    }

    /// <summary>Rail button: a large glyph over a one-word label, with a count dot on the glyph.</summary>
    private StackPanel RailContent(string key, string glyph, string pt)
    {
        var fg = new System.Windows.Data.Binding(nameof(ListBoxItem.Foreground))
        {
            RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(ListBoxItem), 1)
        };
        var icon = new TextBlock
        {
            Text = ((char)Convert.ToInt32(glyph, 16)).ToString(), FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 21,
            HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 0)
        };
        icon.SetBinding(TextBlock.ForegroundProperty, fg);
        var dot = new Border
        {
            MinWidth = 16, Height = 16, CornerRadius = new CornerRadius(8), Padding = new Thickness(4, 0, 4, 0), Background = Ui.Br("Warning"),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(26, -6, 0, 0),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x0E, 0x0F, 0x11)), BorderThickness = new Thickness(2), Visibility = Visibility.Collapsed,
            Child = new TextBlock { FontSize = 9, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x1A, 0x12, 0x02)), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        };
        _groupDots[key] = dot;
        var label = new TextBlock
        {
            Text = L.S(key == "Speed" ? "Speed" : key, pt), FontSize = 10.5, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.NoWrap, Margin = new Thickness(0, 6, 0, 0), HorizontalAlignment = HorizontalAlignment.Center
        };
        label.SetBinding(TextBlock.ForegroundProperty, fg);
        var top = new Grid { Height = 28 };
        top.Children.Add(icon);
        top.Children.Add(dot);
        return new StackPanel { Children = { top, label } };
    }

    /// <summary>The open group's pages as tabs, each with its illustration and count pill.</summary>
    private void ShowTabs(string group)
    {
        SubTabs.Children.Clear();
        _pills.Clear();
        foreach (var e in _entries.Where(x => x.Group == group))
        {
            var on = e.Title == _page;
            var pill = new Border
            {
                CornerRadius = new CornerRadius(8), Padding = new Thickness(6, 0, 6, 1), Background = Ui.Tint("Warning", 0x2A), Visibility = Visibility.Collapsed,
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0),
                Child = new TextBlock { FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = Ui.Br("Warning") }
            };
            _pills[e.Title] = pill;
            var text = new TextBlock
            {
                Text = L.T(e.Title), FontSize = 13, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.NoWrap,
                Margin = new Thickness(10, 0, 0, 0), Foreground = Ui.Br(on ? "Text" : "Muted")
            };
            var tab = new Border
            {
                CornerRadius = new CornerRadius(13), Padding = new Thickness(6, 6, 12, 6), Margin = new Thickness(0, 0, 8, 4), Cursor = System.Windows.Input.Cursors.Hand,
                BorderThickness = new Thickness(1), BorderBrush = on ? new SolidColorBrush(Color.FromRgb(0x2E, 0x30, 0x36)) : Brushes.Transparent,
                Background = on ? new SolidColorBrush(Color.FromRgb(0x1D, 0x1F, 0x23)) : Brushes.Transparent,
                Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { Ui.Spot(e.Title, 30, !on), text, pill } }
            };
            System.Windows.Automation.AutomationProperties.SetName(tab, e.Title);
            if (!on)
            {
                tab.MouseEnter += (_, _) => { tab.Background = Ui.Br("Hover"); text.Foreground = Ui.Br("Text"); };
                tab.MouseLeave += (_, _) => { tab.Background = Brushes.Transparent; text.Foreground = Ui.Br("Muted"); };
            }
            var title = e.Title;
            tab.MouseLeftButtonUp += (_, _) => Navigate(title);
            SubTabs.Children.Add(tab);
        }
    }

    private void RefreshPills()
    {
        if (AppState.Engine is null) return;
        var counts = Optimizer.Pending(Optimizer.Items(), Optimizer.Balanced).GroupBy(i => i.Tweak.Category).ToDictionary(g => g.Key, g => g.Count());
        foreach (var (title, pill) in _pills)
        {
            if (title == "Cleanup") continue;
            var n = counts.GetValueOrDefault(title);
            ((TextBlock)pill.Child).Text = n.ToString();
            pill.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
            pill.ToolTip = L.S($"{n} recommended improvement(s)", $"{n} melhoria(s) recomendada(s)");
        }
        foreach (var (group, dot) in _groupDots)
        {
            var n = _entries.Where(e => e.Group == group).Sum(e => counts.GetValueOrDefault(e.Title));
            ((TextBlock)dot.Child).Text = n.ToString();
            dot.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
            dot.ToolTip = L.S($"{n} recommended improvement(s)", $"{n} melhoria(s) recomendada(s)");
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
            Close();
            return;
        }
        Intro.Visibility = Visibility.Collapsed;
        if (capture) { await CaptureAsync(args[cap + 1]); return; }
        RefreshAlerts();
        RefreshPills();
        Navigate("Dashboard");
        CheckJournal();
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
        Close();
    }

    /// <summary>Capture helper: texts that can reach a dialog or a details panel and still come out in English.</summary>
    private static IEnumerable<string> Untranslated()
    {
        var texts = AppState.AllTweaks.SelectMany(t => new[] { t.Name, t.Summary, t.Description, t.Technical, t.SideEffects, t.Benefits, t.Drawbacks, t.SecurityWarning ?? "", t.Lab ?? "", t.AntiCheatNote ?? "" })
            .Concat(Ouroboros.Core.Cleanup.CleanupEngine.Categories.SelectMany(c => new[] { c.Name, c.Contains, c.WhyItExists, c.AfterDeletion }))
            .Concat(Ouroboros.Core.Services.ServiceManager.List(AppState.System, new HashSet<string>()).Where(r => r.Info.Required == "Optional")
                .SelectMany(r => new[] { r.Info.Purpose, r.Info.SideEffects }))
            .Concat([
                "\"Service BcastDVRUserService: Disabled\" was not applied: The parameter is incorrect. All changes were rolled back.",
                Notes.Gpu, Notes.Input, Notes.Usb, Notes.Network, Notes.Display]);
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
        var entry = _entries.First(e => e.Title == title);
        _page = title;
        SelectGroup(entry.Group);
        ShowTabs(entry.Group);
        RefreshPills();
        try
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Host.Content = entry.Create();
            AppState.Log($"page {title} built in {sw.ElapsedMilliseconds} ms");
            if (Anim.Enabled)
            {
                Host.BeginAnimation(OpacityProperty, Anim.To(1, 180, from: 0));
                HostShift.BeginAnimation(TranslateTransform.YProperty, Anim.To(0, 280, from: 10));
            }
        }
        catch (Exception ex)
        {
            AppState.Log($"page {entry.Title} failed: {ex}");
            Host.Content = new TextBlock { Text = $"This page could not be loaded: {ex.Message}", Margin = new Thickness(28) };
        }
    }

    private void Nav_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncing || Nav.SelectedItem is not ListBoxItem { Tag: string group }) return;
        if (_page is null || GroupOf(_page) != group) Navigate(_entries.First(x => x.Group == group).Title);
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
