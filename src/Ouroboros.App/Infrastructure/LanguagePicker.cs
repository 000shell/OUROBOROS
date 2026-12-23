using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Ouroboros.App.Infrastructure;

/// <summary>Shows the current language; a click opens the list of languages with their flags and countries.</summary>
public sealed class LanguagePicker : Button
{
    public LanguagePicker(bool country = false)
    {
        var now = L.Languages.First(l => l.Code == L.Code);
        Style = Ui.St("Ghost");
        Padding = new Thickness(9, 5, 10, 6);
        AutomationProperties.SetName(this, $"{L.S("Language", "Idioma")}: {now.Name} ({now.Country})");
        var face = new StackPanel { Orientation = Orientation.Horizontal, Children = { Flag(now.Code, 15), Word(country ? $"{now.Name} ({now.Country})" : now.Name, "Text", 12.5, 8) } };
        face.Children.Add(new TextBlock { Text = "\uE70D", FontFamily = Ui.IconFont, FontSize = 9.5, Foreground = Ui.Br("Muted"), Margin = new Thickness(8, 1, 0, 0), VerticalAlignment = VerticalAlignment.Center });
        Content = face;
        Click += (_, _) => Menu().IsOpen = true;
    }

    /// <summary>The list of languages; public so that the interface test can choose one.</summary>
    public ContextMenu Menu()
    {
        var menu = new ContextMenu { PlacementTarget = this, Placement = PlacementMode.Top };
        foreach (var l in L.Languages)
        {
            var row = new DockPanel { Width = 214 };
            if (l.Code == L.Code)
            {
                var check = new TextBlock { Text = "\uE73E", FontFamily = Ui.IconFont, FontSize = 12, Foreground = Ui.Br("AccentHover"), VerticalAlignment = VerticalAlignment.Center };
                DockPanel.SetDock(check, Dock.Right);
                row.Children.Add(check);
            }
            row.Children.Add(Flag(l.Code, 18));
            row.Children.Add(new StackPanel { Children = { Word(l.Name, "Text", 13.5, 12), Word(l.Country, "Muted", 11.5, 12) } });
            var item = new MenuItem { Header = row, Tag = l.Code };
            AutomationProperties.SetName(item, $"{l.Name} ({l.Country})");
            item.Click += (_, _) => ((MainWindow)Application.Current.MainWindow).SetLanguage(l.Code);
            menu.Items.Add(item);
        }
        return menu;
    }

    private static TextBlock Word(string text, string brush, double size, double left) =>
        new() { Text = text, FontSize = size, Foreground = Ui.Br(brush), Margin = new Thickness(left, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };

    /// <summary>Drawn here because Windows has no flag characters. 36 x 24 units, simplified for a small size.</summary>
    public static FrameworkElement Flag(string code, double height)
    {
        var d = new DrawingGroup();
        void Fill(string color, Geometry g) => d.Children.Add(new GeometryDrawing(new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)), null, g));
        void Rect(string color, double x, double y, double w, double h) => Fill(color, new RectangleGeometry(new Rect(x, y, w, h)));
        void Dot(string color, double x, double y, double r) => Fill(color, new EllipseGeometry(new Point(x, y), r, r));
        switch (code)
        {
            case "en":
                Rect("#FFFFFF", 0, 0, 36, 24);
                for (int i = 0; i < 7; i++) Rect("#B22234", 0, i * 48 / 13.0, 36, 24 / 13.0);
                Rect("#3C3B6E", 0, 0, 14.4, 7 * 24 / 13.0);
                for (int y = 0; y < 5; y++)
                    for (int x = 0; x < (y % 2 == 0 ? 6 : 5); x++) Dot("#FFFFFF", 1.7 + x * 2.2 + (y % 2) * 1.1, 1.7 + y * 2.4, 0.62);
                break;
            case "pt":
                Rect("#009739", 0, 0, 36, 24);
                Fill("#FEDD00", Geometry.Parse("M 18,2.6 L 33,12 L 18,21.4 L 3,12 Z"));
                Dot("#012169", 18, 12, 5.4);
                d.Children.Add(new GeometryDrawing(null, new Pen(Brushes.White, 1.1), Geometry.Parse("M 12.9,10.6 Q 18.5,9.7 23,13.9")));
                break;
            case "es":
                Rect("#AA151B", 0, 0, 36, 24);
                Rect("#F1BF00", 0, 6, 36, 12);
                break;
            case "fr":
                Rect("#0055A4", 0, 0, 12, 24); Rect("#FFFFFF", 12, 0, 12, 24); Rect("#EF4135", 24, 0, 12, 24);
                break;
            case "ru":
                Rect("#FFFFFF", 0, 0, 36, 8); Rect("#0039A6", 0, 8, 36, 8); Rect("#D52B1E", 0, 16, 36, 8);
                break;
        }
        d.ClipGeometry = new RectangleGeometry(new Rect(0, 0, 36, 24));
        d.Freeze();
        return new Border { Width = height * 1.5, Height = height, CornerRadius = new CornerRadius(2.5), Background = new DrawingBrush(d), VerticalAlignment = VerticalAlignment.Center };
    }
}
