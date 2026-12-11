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

    public static Border Badge(string text, string tone = "Muted", string? tip = null)
    {
        var fg = Br(tone == "Muted" ? "Muted" : tone);
        var b = new Border
        {
            Style = St("Badge"), BorderBrush = fg, Background = Brushes.Transparent, Opacity = 0.95,
            Child = new TextBlock { Text = text, FontSize = 11, Foreground = fg, TextWrapping = TextWrapping.NoWrap }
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
            BorderBrush = Br(tone), BorderThickness = new Thickness(1, 1, 1, 1), CornerRadius = new CornerRadius(6),
            Background = Br("Surface"), Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 0, 0, 8), Child = row
        };
    }

    public static Button Button(string text, Action click, string? style = null)
    {
        var b = new Button { Content = text };
        if (style is not null) b.Style = St(style);
        b.Click += (_, _) => click();
        return b;
    }

    /// <summary>Standard page: title, subtitle, optional toolbar, scrolling body.</summary>
    public static (UIElement Root, StackPanel Body, StackPanel Toolbar) Page(string title, string subtitle, bool scroll = true)
    {
        var body = new StackPanel { Margin = new Thickness(28, 8, 28, 28) };
        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 4) };
        var header = new StackPanel { Margin = new Thickness(28, 12, 28, 4) };
        header.Children.Add(new TextBlock { Text = title, Style = St("H1") });
        header.Children.Add(new TextBlock { Text = subtitle, Style = St("MutedText"), Margin = new Thickness(0, 4, 0, 0), MaxWidth = 820, HorizontalAlignment = HorizontalAlignment.Left });
        header.Children.Add(toolbar);
        var dock = new DockPanel();
        DockPanel.SetDock(header, Dock.Top);
        dock.Children.Add(header);
        dock.Children.Add(scroll ? new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } : body);
        return (dock, body, toolbar);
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
