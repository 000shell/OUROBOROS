using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.App.Infrastructure;

/// <summary>Small builders so every page uses the same components.</summary>
public static class Ui
{
    public static Brush Br(string key) => (Brush)Application.Current.Resources[key];
    public static Style St(string key) => (Style)Application.Current.Resources[key];

    public static Border Badge(string text, string tone = "Muted", string? tip = null, string? glyph = null)
    {
        var fg = Br(tone == "Muted" ? "Muted" : tone);
        var tint = fg is SolidColorBrush s ? new SolidColorBrush(Color.FromArgb(0x1F, s.Color.R, s.Color.G, s.Color.B)) : Brushes.Transparent;
        var edge = fg is SolidColorBrush s2 ? new SolidColorBrush(Color.FromArgb(0x55, s2.Color.R, s2.Color.G, s2.Color.B)) : fg;
        var b = new Border
        {
            Style = St("Badge"), BorderBrush = edge, Background = tint,
            Child = glyph is null
                ? new TextBlock { Text = text, FontSize = 11, FontWeight = FontWeights.Bold, Foreground = fg, TextWrapping = TextWrapping.NoWrap }
                : new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Children =
                    {
                        new TextBlock { Text = ((char)Convert.ToInt32(glyph, 16)).ToString(), FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 10.5, Foreground = fg, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0) },
                        new TextBlock { Text = text, FontSize = 11, FontWeight = FontWeights.Bold, Foreground = fg, TextWrapping = TextWrapping.NoWrap, VerticalAlignment = VerticalAlignment.Center }
                    }
                }
        };
        if (tip is not null) b.ToolTip = tip;
        return b;
    }

    public static Border Alert(string text, string tone, params (string Label, Action Click)[] actions)
    {
        var row = new DockPanel();
        foreach (var (label, click) in actions.Reverse())
        {
            var btn = Button(label, click);
            DockPanel.SetDock(btn, Dock.Right);
            btn.Margin = new Thickness(8, 0, 0, 0);
            row.Children.Add(btn);
        }
        row.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center });
        return new Border
        {
            BorderBrush = Br(tone), BorderThickness = new Thickness(1, 1, 1, 1), CornerRadius = new CornerRadius(10),
            Background = Br("Surface"), Padding = new Thickness(14, 10, 14, 10), Margin = new Thickness(0, 0, 0, 8), Child = row
        };
    }

    public static Button Button(string text, Action click, string? style = null)
    {
        var b = new Button { Content = text };
        if (style is not null) b.Style = St(style);
        b.Click += (_, _) => click();
        return b;
    }

    /// <summary>Segoe MDL2 Assets glyphs (present on every Windows 10 and 11 install), by page, category or cleanup id.</summary>
    public static readonly Dictionary<string, string> Icons = new()
    {
        ["Dashboard"] = "E80F", ["Hardware"] = "E7F8", ["Windows"] = "E8A9", ["Privacy"] = "E72E",
        ["Security & Updates"] = "EA18", ["CPU & Power"] = "E950", ["Gaming"] = "E7FC", ["GPU"] = "E964",
        ["Mouse & Keyboard"] = "E962", ["Keyboard"] = "E765", ["Mouse"] = "E962", ["USB & HID"] = "E88E", ["Network"] = "E839", ["Display"] = "E7F4",
        ["Services"] = "E90F", ["Startup"] = "E7E8", ["Cleanup"] = "ED25", ["Tweak Database"] = "E8F1",
        ["Restore Center"] = "E777", ["Apps"] = "E71D", ["Profiles"] = "E74E", ["Settings"] = "E713", ["Documentation"] = "E8A5", ["Drivers"] = "E964",
        ["user-temp"] = "ED25", ["windows-temp"] = "ED25", ["dx-shader"] = "E7FC", ["nvidia-shader"] = "E7FC",
        ["amd-shader"] = "E7FC", ["intel-shader"] = "E7FC", ["thumbnails"] = "E8B9", ["recycle-bin"] = "E74D",
        ["wu-download"] = "E895", ["browser-cache"] = "E774", ["crash-dumps"] = "E7BA", ["wer"] = "E7BA", ["cbs-logs"] = "E9F9",
        ["Audio"] = "E767", ["Visual Effects"] = "E790", ["Storage & Memory"] = "EDA2", ["Storage"] = "EDA2", ["Basic"] = "E73E", ["Balanced"] = "E945", ["Extreme"] = "E7C1",
    };

    public static string Glyph(string key) => ((char)Convert.ToInt32(Icons.GetValueOrDefault(key, "E10C"), 16)).ToString();

    public static readonly FontFamily IconFont = new("Segoe Fluent Icons, Segoe MDL2 Assets");

    /// <summary>Tooltip with a title and one explanation.</summary>
    public static ToolTip Tip(string title, string text) => new()
    {
        MaxWidth = 360,
        Content = new StackPanel
        {
            Children =
            {
                new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.SemiBold },
                new TextBlock { Text = text, FontSize = 13, Foreground = Br("Muted"), Margin = new Thickness(0, 4, 0, 0) }
            }
        }
    };

    private static TextBlock GlyphText(string hex, double size, Brush fg) => new()
    {
        Text = ((char)Convert.ToInt32(hex, 16)).ToString(), FontFamily = IconFont, FontSize = size, Foreground = fg,
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
    };

    /// <summary>
    /// Page illustration: the page's object drawn large in its own color on a tinted plate, with a small badge
    /// for what OUROBOROS does to it. Small sizes drop the badge.
    /// </summary>
    public static Grid Spot(string key, double size, bool dim = false, string? glyph = null)
    {
        // Monochrome on purpose: a quiet plate and a line icon. Color is kept for meaning (accent, warnings).
        var g = new Grid { Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center, Opacity = dim ? 0.75 : 1 };
        g.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(Math.Min(12, size * 0.26)), BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x36, 0x36, 0x36)), Background = new SolidColorBrush(Color.FromRgb(0x1C, 0x1C, 0x1C))
        });
        g.Children.Add(GlyphText(glyph ?? Icons.GetValueOrDefault(key, "E10C"), size * 0.42, Br(dim ? "Muted" : "Text")));
        return g;
    }

    /// <summary>Glyph that shows what one tweak touches, picked from its id; falls back to the category glyph.</summary>
    public static string TweakGlyph(Ouroboros.Core.Tweaks.TweakDefinition t)
    {
        var id = t.Id;
        (string Word, string Glyph)[] rules =
        [
            ("fast-repeat", "E8EE"), ("turbo-repeat", "E945"), ("stickykeys", "E752"), ("language-hotkey", "F2B7"), ("filterkeys", "E71C"), ("togglekeys", "E74F"), ("highcontrast", "E793"), ("narrator", "E767"),
            ("precision-off", "E7C2"), ("speed-1to1", "E8B0"), ("hover-fast", "E8A7"), ("mousekeys", "E961"),
            ("dynamic-tick", "E916"), ("platform-tick", "E964"), ("tsc-sync", "E895"), ("responsiveness", "E9D9"), ("aspm", "E945"), ("power-throttling", "E7F4"), ("sysmain", "E7B8"), ("search-indexer", "E721"),
            ("low-latency", "E916"), ("vsync", "E895"), ("shader-cache", "E74E"), ("threaded", "E950"), ("prefer-max", "E945"), ("audio-ducking", "E767"), ("fso", "E740"), ("games-high", "E9D9"),
            ("typing", "E765"), ("online-speech", "E720"), ("language-list", "F2B7"), ("feedback", "ED15"), ("app-launch", "E9F9"), ("settings-sync", "E895"), ("cross-device", "E8EA"), ("app-inventory", "EA37"),
            ("last-access", "E823"), ("short-names", "E8AC"), ("disk-sleep", "EDA2"), ("lockscreen", "E72E"), ("settings-suggestions", "E713"), ("win.tips", "E82F"), ("welcome", "E8BD"), ("explorer-ads", "E8B7"),
            ("autoplay", "E88E"), ("driver-search", "E896"), ("maintenance", "E90F"), ("toasts", "EA8F"), ("remote-assistance", "E8AF"), ("restart-apps", "E72C"), ("end-task", "E711"), ("startup-delay", "E916"),
            ("mouse.", "E962"), ("hover", "E962"), ("keyboard", "E765"), ("keys.", "E765"), ("narrator", "E765"), ("highcontrast", "E765"),
            ("startup-tips", "E82F"), ("start-recommended", "E8A9"), ("click-to-do", "E99A"), ("paint-ai", "E790"), ("notepad-ai", "E70F"), ("edge-ai", "E774"), ("long-paths", "E8B7"), ("location", "E81D"), ("controller", "E7FC"), ("game-dvr", "E714"), ("fso", "E740"), ("mmcss", "EC4A"), ("game-mode", "E7FC"),
            ("nvidia", "E964"), ("hags", "E964"), ("mpo", "E7F4"),
            ("transparency", "E790"), ("animation", "E7C1"), ("shadow", "E771"), ("peek", "E890"), ("wallpaper", "E91B"),
            ("telemetry", "E9D9"), ("diagtrack", "E9D9"), ("advertising", "E8EC"), ("activity", "E81C"), ("error-reporting", "E7BA"), ("tailored", "E8EC"),
            ("update", "E895"), ("defender", "EA18"), ("firewall", "EA18"), ("delivery", "E896"),
            ("throttling", "E945"), ("priority", "E7C1"), ("responsiveness", "E7C1"), ("sysmain", "ED25"), ("search", "E721"), ("indexer", "E721"),
            ("selective-suspend", "E88E"), ("aspm", "E7E8"), ("net.", "E839"), ("startup", "E7E8"), ("fast-startup", "E7E8"),
            ("boot.", "E916"), ("tick", "E916"), ("tsc", "E916"), ("last-access", "EDA2"), ("short-names", "EDA2"), ("prefetch", "ED25"), ("paging", "E950"),
            ("copilot", "E99A"), ("recall", "E99A"), ("web-search", "E721"), ("widgets", "E774"), ("news", "E774"), ("consumer", "E719"), ("suggestions", "E719"),
            ("background-apps", "E8A9"), ("menu-delay", "E700"),
        ];
        foreach (var (w, gl) in rules) if (id.Contains(w, StringComparison.OrdinalIgnoreCase)) return gl;
        return Icons.GetValueOrDefault(t.Category, "E10C");
    }

    public static SolidColorBrush Tint(string key, byte alpha) =>
        Br(key) is SolidColorBrush s ? new SolidColorBrush(Color.FromArgb(alpha, s.Color.R, s.Color.G, s.Color.B)) : new SolidColorBrush(Colors.Transparent);

    /// <summary>A glyph in a tinted rounded square, used at the start of cards and tiles.</summary>
    public static Border IconBox(string key, string tone = "Accent", double size = 38) => new()
    {
        // Neutral plate; the glyph keeps its tone only when the tone means something (warning, danger, success).
        Width = size, Height = size, CornerRadius = new CornerRadius(Math.Min(12, size * 0.26)),
        Background = new SolidColorBrush(Color.FromRgb(0x1C, 0x1C, 0x1C)), BorderBrush = new SolidColorBrush(Color.FromRgb(0x36, 0x36, 0x36)),
        BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Top,
        Child = new TextBlock
        {
            Text = Glyph(key), FontFamily = IconFont, FontSize = size * 0.42, Foreground = Br(tone is "Warning" or "Danger" ? tone : "Text"),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        }
    };

    /// <summary>Circular gauge with the percentage in the middle; the arc animates in.</summary>
    public static Grid Ring(int percent, double size, string tone, int from = 0)
    {
        double stroke = size * 0.085, r = (size - stroke) / 2;
        var g = new Grid { Width = size, Height = size };
        g.Children.Add(new System.Windows.Shapes.Ellipse { Stroke = Br("Raised"), StrokeThickness = stroke });
        var arc = new System.Windows.Shapes.Path { Stroke = Br(tone), StrokeThickness = stroke, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
        void Draw(double p)
        {
            p = Math.Clamp(p, 0.001, 0.9999);
            double a = p * 2 * Math.PI, cx = size / 2, cy = size / 2;
            var fig = new PathFigure { StartPoint = new Point(cx, cy - r) };
            fig.Segments.Add(new ArcSegment(new Point(cx + r * Math.Sin(a), cy - r * Math.Cos(a)), new Size(r, r), 0, p > 0.5, SweepDirection.Clockwise, true));
            arc.Data = new PathGeometry([fig]);
        }
        Draw(percent / 100.0);
        if (Anim.Enabled && percent != from)
        {
            var t0 = DateTime.Now;
            EventHandler? tick = null;
            tick = (_, _) =>
            {
                var k = Math.Min(1, (DateTime.Now - t0).TotalMilliseconds / 1100);
                Draw((from + (percent - from) * (1 - Math.Pow(1 - k, 3))) / 100.0);
                if (k >= 1) CompositionTarget.Rendering -= tick;
            };
            g.Loaded += (_, _) => CompositionTarget.Rendering += tick;
            g.Unloaded += (_, _) => CompositionTarget.Rendering -= tick;
        }
        g.Children.Add(arc);
        var mid = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        var number = new TextBlock { Text = $"{percent}%", Style = St("Stat"), FontSize = size * 0.24, HorizontalAlignment = HorizontalAlignment.Center };
        Anim.CountUp(number, percent, v => $"{Math.Round(v)}%", 1100, from);
        mid.Children.Add(number);
        g.Children.Add(mid);
        return g;
    }

    /// <summary>Small stat card: icon, big value, caption; optional click.</summary>
    public static Border Tile(string icon, string tone, string value, string caption, Action? click = null)
    {
        var sp = new StackPanel();
        var box = IconBox(icon, tone, 34);
        box.HorizontalAlignment = HorizontalAlignment.Left;
        sp.Children.Add(box);
        var v = new TextBlock { Text = value, Style = St("Stat"), FontSize = 24, Margin = new Thickness(0, 12, 0, 0) };
        sp.Children.Add(v);
        sp.Children.Add(new TextBlock { Text = caption, Style = St("MutedText"), FontSize = 12.5 });
        var b = new Border { Child = sp, Style = St("Card"), Margin = new Thickness(0, 0, 14, 0), Tag = v };
        if (click is not null) { b.Cursor = System.Windows.Input.Cursors.Hand; b.MouseLeftButtonUp += (_, _) => click(); Anim.Lift(b); }
        return b;
    }

    /// <summary>Standard page: title, subtitle, optional toolbar, scrolling body.</summary>
    public static (UIElement Root, StackPanel Body, StackPanel Toolbar) Page(string title, string subtitle, bool scroll = true)
    {
        var body = new StackPanel { Margin = new Thickness(32, 10, 32, 32) };
        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 4) };
        var header = new StackPanel { Margin = new Thickness(32, 18, 32, 4) };
        var titles = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var h1 = new TextBlock { Text = title, Style = St("H1") };
        titles.Children.Add(h1);
        if (subtitle.Length > 0) titles.Children.Add(new TextBlock { Text = subtitle, Style = St("MutedText"), Margin = new Thickness(0, 4, 0, 0), MaxWidth = 820, HorizontalAlignment = HorizontalAlignment.Left });
        header.Children.Add(titles);
        header.Children.Add(toolbar);
        var dock = new DockPanel();
        DockPanel.SetDock(header, Dock.Top);
        dock.Children.Add(header);
        dock.Children.Add(scroll ? new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } : body);
        bool shown = false;
        body.Loaded += (_, _) =>
        {
            if (shown) return;
            shown = true;
            Anim.Stagger(body);
        };
        return (dock, body, toolbar);
    }

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    /// <summary>Secondary window (file lists, comparisons): dark title bar, translated title, Esc closes, pops in.</summary>
    public static Window Sheet(string title, double width, double height, DependencyObject owner)
    {
        var win = new Window
        {
            Title = L.T(title), Width = width, Height = height, Background = Br("Surface"), ShowInTaskbar = false,
            Owner = Window.GetWindow(owner), WindowStartupLocation = WindowStartupLocation.CenterOwner,
            FontFamily = (FontFamily)Application.Current.Resources["UiFont"]
        };
        win.SourceInitialized += (_, _) =>
        {
            var hwnd = new System.Windows.Interop.WindowInteropHelper(win).Handle;
            int on = 1;
            if (DwmSetWindowAttribute(hwnd, 20, ref on, sizeof(int)) != 0) DwmSetWindowAttribute(hwnd, 19, ref on, sizeof(int));
        };
        win.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) win.Close(); };
        win.Loaded += (_, _) => { if (win.Content is UIElement c) Anim.Pop(c, from: 0.96, ms: 360); };
        return win;
    }

    /// <summary>Shows or hides an expandable section; it slides in when shown.</summary>
    public static void Toggle(UIElement e)
    {
        e.Visibility = e.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        if (e.Visibility == Visibility.Visible) Anim.Unfold(e);
    }

    /// <summary>A web address that opens in the browser. Only https: the address comes from the tweak database.</summary>
    public static TextBlock Link(string url)
    {
        var link = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run(url)) { Foreground = Br("AccentHover"), TextDecorations = null };
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps)
        {
            link.NavigateUri = uri;
            link.RequestNavigate += (_, e) => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        return new TextBlock(link) { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 1, 0, 1) };
    }

    public static TextBlock H2(string text) => new() { Text = text, Style = St("H2") };
    public static TextBlock Muted(string text) => new() { Text = text, Style = St("MutedText") };

    public static Grid KeyValues(IEnumerable<(string Key, string Value)> rows, double keyWidth = 230)
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(keyWidth) });
        g.ColumnDefinitions.Add(new ColumnDefinition());
        int i = 0;
        foreach (var (k, v) in rows)
        {
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var kt = new TextBlock { Text = k, Style = St("MutedText"), Margin = new Thickness(0, 4, 12, 4) };
            var vt = new TextBox { Text = v, IsReadOnly = true, BorderThickness = new Thickness(0), Background = Brushes.Transparent, Padding = new Thickness(0), Margin = new Thickness(0, 4, 0, 4), TextWrapping = TextWrapping.Wrap };
            Grid.SetRow(kt, i); Grid.SetRow(vt, i); Grid.SetColumn(vt, 1);
            g.Children.Add(kt); g.Children.Add(vt);
            i++;
        }
        return g;
    }

    public static Border Panel(UIElement child, Thickness? margin = null) =>
        new() { Style = St("Panel"), Child = child, Margin = margin ?? new Thickness(0, 0, 0, 12) };

    public static string CompatText(Compatibility c) => c switch
    {
        Compatibility.HardwareSpecific => "Hardware specific",
        Compatibility.NotDetected => "Not detected",
        Compatibility.BlockedByDependency => "Blocked by dependency",
        Compatibility.BlockedByConflict => "Blocked by conflict",
        _ => c.ToString()
    };

    public static string CompatTone(Compatibility c) => c switch
    {
        Compatibility.Compatible or Compatibility.HardwareSpecific => "Success",
        Compatibility.Experimental => "Warning",
        Compatibility.Unsupported or Compatibility.NotDetected => "Muted",
        _ => "Warning"
    };

    /// <summary>What the tweak does to FPS: the measured value, or a plain statement that there is none or that it was not measured.</summary>
    public static (string Text, string Tone, string Tip) GainBadge(TweakDefinition t)
    {
        if (t.LabFps is null && t.LabLow is null)
            return t.Evidence == Evidence.NotPerformance
                ? (L.S("No FPS gain", "Sem ganho de FPS"), "Muted", L.S("This is about privacy, comfort or safety. It does not make games faster.", "É sobre privacidade, conforto ou segurança. Não deixa os jogos mais rápidos."))
                : (L.S("FPS: not measured", "FPS: não medido"), "Muted", L.S("We have not measured this one, so we do not promise a gain.", "Ainda não medimos este ajuste, então não prometemos ganho."));
        double fps = t.LabFps ?? 0, low = t.LabLow ?? 0;
        static string P(double v) => Math.Abs(v) < TweakDefinition.LabNoise ? "0%" : $"{(v > 0 ? "+" : "−")}{Math.Round(Math.Abs(v))}%";
        var tip = L.T(t.Lab!);
        if (Math.Abs(fps) < TweakDefinition.LabNoise && Math.Abs(low) < TweakDefinition.LabNoise)
            return (L.S("Tested: no FPS change", "Testado: FPS igual"), "Muted", tip);
        bool worse = t.LabWorse || fps <= -TweakDefinition.LabNoise || low <= -TweakDefinition.LabNoise;
        return (L.S($"Tested: about {P(fps)} FPS, 1% low {P(low)}", $"Testado: cerca de {P(fps)} FPS, 1% low {P(low)}"), worse ? "Danger" : "Success", tip);
    }

    public static (string Text, string Tone, string Tip) EvidenceBadge(Evidence e) => e switch
    {
        Evidence.PerformanceVerified => ("Performance verified", "Success", "Measured, repeatable improvement in the OUROBOROS lab on the hardware shown."),
        Evidence.HardwareSpecific => ("Hardware specific", "Accent", "Only useful on specific hardware."),
        Evidence.Conditional => ("Conditional", "Accent", "Helps in specific situations; no universal benefit."),
        Evidence.Experimental => ("Experimental", "Warning", "Not enough evidence yet. Lab testing decides its classification."),
        Evidence.NoMeasurableBenefit => ("No measurable benefit", "Muted", "Lab tests found no statistically meaningful improvement."),
        Evidence.NotRecommended => ("Not recommended", "Danger", "Caused instability, regressions or unacceptable risk."),
        _ => ("No performance claim", "Muted", "A privacy, security or quality-of-life setting. OUROBOROS makes no FPS claim for it.")
    };
}
