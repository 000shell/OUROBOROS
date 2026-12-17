using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Ouroboros.App.Infrastructure;

/// <summary>Dark, themed replacement for MessageBox.</summary>
public static class Dialog
{
    private static Brush B(string key) => (Brush)Application.Current.Resources[key];

    public static bool Confirm(string title, string body, string ok = "Continue", bool danger = false, string? warning = null) =>
        Show(title, body, ok, "Cancel", danger, warning);

    public static void Info(string title, string body) => Show(title, body, "OK", null, false, null);

    /// <summary>Pick one option. Returns null when cancelled.</summary>
    public static string? Choose(string title, string body, IReadOnlyList<(string Value, string Label)> options, string? current, string? warning = null)
    {
        var panel = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        var radios = new List<(RadioButton, string)>();
        foreach (var (value, label) in options)
        {
            var rb = new RadioButton
            {
                Content = new TextBlock { Text = label }, GroupName = "choice", IsChecked = value == current,
                Foreground = B("Text"), Margin = new Thickness(0, 4, 0, 4)
            };
            radios.Add((rb, value));
            panel.Children.Add(rb);
        }
        string? picked = null;
        var ok = ShowCustom(title, body, panel, "Apply", warning, () =>
        {
            picked = radios.FirstOrDefault(r => r.Item1.IsChecked == true).Item2;
            return picked is not null;
        });
        return ok ? picked : null;
    }

    private static bool ShowCustom(string title, string body, UIElement extra, string ok, string? warning, Func<bool> accept)
    {
        var win = new Window
        {
            Title = title, Width = 520, SizeToContent = SizeToContent.Height, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize, Background = B("Surface"), ShowInTaskbar = false, WindowStyle = WindowStyle.ToolWindow
        };
        if (Application.Current.MainWindow is { IsVisible: true } owner) win.Owner = owner;
        var root = new StackPanel { Margin = new Thickness(26, 24, 26, 22) };
        root.Children.Add(new TextBlock { Text = title, FontSize = 19, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 12) });
        if (warning is not null)
            root.Children.Add(new TextBlock { Text = "⚠  " + warning, Foreground = B("Warning"), Margin = new Thickness(0, 0, 0, 10) });
        root.Children.Add(new TextBlock { Text = body, Foreground = B("Muted") });
        root.Children.Add(extra);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
        var c = new Button { Content = "Cancel", IsCancel = true, Margin = new Thickness(0, 0, 8, 0), MinWidth = 90 };
        c.Click += (_, _) => win.Close();
        var o = new Button { Content = ok, MinWidth = 90, Style = (Style)Application.Current.Resources["Primary"] };
        bool result = false;
        o.Click += (_, _) => { if (accept()) { result = true; win.Close(); } };
        buttons.Children.Add(c);
        buttons.Children.Add(o);
        root.Children.Add(buttons);
        Frame(win, root);
        win.ShowDialog();
        return result;
    }

    /// <summary>Borderless rounded card with a soft shadow; drag anywhere to move, Esc cancels. Pops in.</summary>
    private static void Frame(Window win, UIElement content)
    {
        win.WindowStyle = WindowStyle.None;
        win.AllowsTransparency = true;
        win.Background = Brushes.Transparent;
        win.FontFamily = (FontFamily)Application.Current.Resources["UiFont"];
        win.Width += 32;
        var card = new Border
        {
            Margin = new Thickness(16), CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(1),
            Background = B("PanelFill"), BorderBrush = B("PanelEdge"), Child = content, RenderTransformOrigin = new Point(0.5, 0.5),
            Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = 24, ShadowDepth = 4, Opacity = 0.6 }
        };
        card.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == System.Windows.Input.MouseButtonState.Pressed) win.DragMove(); };
        win.Content = card;
        if (!Anim.Enabled) return;
        var scale = new ScaleTransform(0.9, 0.9);
        card.RenderTransform = scale;
        win.Opacity = 0;
        win.Loaded += (_, _) =>
        {
            // scale-in-center with a soft overshoot.
            win.BeginAnimation(UIElement.OpacityProperty, Anim.To(1, 200));
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, Anim.To(1, 380, ease: Anim.Back));
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, Anim.To(1, 380, ease: Anim.Back));
        };
    }

    public static bool Show(string title, string body, string ok, string? cancel, bool danger, string? warning)
    {
        var win = new Window
        {
            Title = title, Width = 520, SizeToContent = SizeToContent.Height, MaxHeight = 640,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize,
            Background = B("Surface"), ShowInTaskbar = false, WindowStyle = WindowStyle.ToolWindow
        };
        if (Application.Current.MainWindow is { IsVisible: true } owner && owner != win) win.Owner = owner;

        var root = new StackPanel { Margin = new Thickness(26, 24, 26, 22) };
        root.Children.Add(new TextBlock { Text = title, FontSize = 19, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 12) });
        if (warning is not null)
        {
            root.Children.Add(new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x3A, 0x16, 0x18)), BorderBrush = B("Danger"), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 11, 14, 11), Margin = new Thickness(0, 0, 0, 12),
                Child = new TextBlock { Text = "⚠  " + warning, Foreground = B("Text"), FontWeight = FontWeights.SemiBold }
            });
        }
        root.Children.Add(new ScrollViewer
        {
            MaxHeight = 420, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = new TextBlock { Text = body, Foreground = B("Muted"), LineHeight = 20 }
        });
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
        bool result = false;
        if (cancel is not null)
        {
            var c = new Button { Content = cancel, IsCancel = true, Margin = new Thickness(0, 0, 8, 0), MinWidth = 90 };
            c.Click += (_, _) => win.Close();
            buttons.Children.Add(c);
        }
        var okButton = new Button
        {
            Content = ok, IsDefault = cancel is null, MinWidth = 90,
            Style = (Style)Application.Current.Resources[danger ? "DangerButton" : "Primary"]
        };
        okButton.Click += (_, _) => { result = true; win.Close(); };
        buttons.Children.Add(okButton);
        root.Children.Add(buttons);
        Frame(win, root);
        win.ShowDialog();
        return result;
    }
}
