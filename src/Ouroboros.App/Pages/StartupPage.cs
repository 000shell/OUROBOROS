using System.Windows;
using System.Windows.Controls;
using Ouroboros.App.Infrastructure;
using Ouroboros.Core.Startup;

namespace Ouroboros.App.Pages;

public sealed class StartupPage : UserControl
{
    private readonly StackPanel _body;

    public StartupPage()
    {
        var (root, body, toolbar) = Ui.Page("Startup",
            "Programs that start when you sign in. Disabling uses the same switch as Task Manager: the entry stays and can be enabled again at any time.");
        _body = body;
        toolbar.Children.Add(Ui.Button("Refresh", Render));
        Content = root;
        Changes.Changed += Render;
        Unloaded += (_, _) => Changes.Changed -= Render;
        Render();
    }

    private void Render()
    {
        _body.Children.Clear();
        var entries = StartupManager.List(AppState.System);
        if (entries.Count == 0) _body.Children.Add(Ui.Muted("No startup entries found in the Run keys or Startup folders."));
        foreach (var e in entries) _body.Children.Add(Row(e));
        _body.Children.Add(Ui.Muted("Scheduled tasks and services that start programs are not listed here. Services are on the Services page. Impact estimates are not shown because Windows does not expose them reliably to other programs."));
    }

    private UIElement Row(StartupEntry e)
    {
        var engine = AppState.Engine;
        var ourId = engine.Applied.Keys.FirstOrDefault(k => k.StartsWith(StartupManager.Prefix) &&
            engine.TryGet(k)?.Actions[0].Target is { } tg && string.Equals(tg, $@"{e.ApprovedPath}\{e.Name}", StringComparison.OrdinalIgnoreCase));

        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var left = new StackPanel();
        left.Children.Add(new TextBlock { Text = e.Name, FontWeight = FontWeights.SemiBold });
        left.Children.Add(new TextBlock { Text = $"{e.Publisher} · {e.Location}", Style = Ui.St("MutedText") });
        left.Children.Add(new TextBox { Text = e.Command, IsReadOnly = true, BorderThickness = new Thickness(0), Background = System.Windows.Media.Brushes.Transparent, Padding = new Thickness(0), Foreground = Ui.Br("Faint"), FontFamily = (System.Windows.Media.FontFamily)Application.Current.Resources["MonoFont"], FontSize = 11.5, TextWrapping = TextWrapping.Wrap });
        var badges = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        badges.Children.Add(Ui.Badge(e.Status, e.Enabled ? "Success" : "Muted"));
        if (e.SecurityRelated) badges.Children.Add(Ui.Badge("Security software", "Danger", "Keep this enabled unless you replace the security software."));
        if (ourId is not null) badges.Children.Add(Ui.Badge("Changed by OUROBOROS", "Accent"));
        if (e.ApprovedPath.StartsWith("HKLM")) badges.Children.Add(Ui.Badge("All users · Admin", "Muted"));
        left.Children.Add(badges);
        g.Children.Add(left);

        Button btn;
        if (ourId is not null) btn = Ui.Button("Restore original", () => Changes.Restore([ourId]));
        else if (e.Enabled)
            btn = Ui.Button("Disable", () =>
            {
                if (e.SecurityRelated && !Dialog.Confirm("Disable security software at startup?",
                        $"{e.Name} looks like security software. If it does not start, the PC may be unprotected until you start it yourself.", "Disable", danger: true))
                    return;
                Changes.Apply([StartupManager.Id(e, enable: false)]);
            });
        else btn = Ui.Button("Enable", () => Changes.Apply([StartupManager.Id(e, enable: true)]));
        btn.VerticalAlignment = VerticalAlignment.Top;
        btn.MinWidth = 120;
        Grid.SetColumn(btn, 1);
        g.Children.Add(btn);
        return new Border { Child = g, BorderBrush = Ui.Br("Line"), BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(0, 10, 0, 10) };
    }
}
