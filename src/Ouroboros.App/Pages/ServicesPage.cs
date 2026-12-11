using System.Windows;
using System.Windows.Controls;
using Ouroboros.App.Infrastructure;
using Ouroboros.Core.Services;

namespace Ouroboros.App.Pages;

public sealed class ServicesPage : UserControl
{
    private static readonly string[] StartTypes = ["Automatic", "AutomaticDelayed", "Manual", "Disabled"];
    private readonly ListBox _list = new() { Style = Ui.St("Rows") };
    private readonly TextBox _search = new() { Width = 260 };
    private readonly CheckBox _knownOnly = new() { Content = "Only services with a description", Margin = new Thickness(14, 0, 0, 0) };
    private List<ServiceRow> _rows = [];

    public ServicesPage()
    {
        var (root, body, toolbar) = Ui.Page("Services",
            "Every Windows service, one at a time. Nothing is changed in bulk. Protected services cannot be disabled. Changes take effect when the service next starts or after a restart.", scroll: false);
        toolbar.Children.Add(new TextBlock { Text = "Search", Style = Ui.St("MutedText"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        toolbar.Children.Add(_search);
        toolbar.Children.Add(_knownOnly);
        _search.TextChanged += (_, _) => Render();
        _knownOnly.Click += (_, _) => Render();
        var missing = ServiceManager.MissingKnown(AppState.System);
        if (missing.Count > 0)
            body.Children.Add(Ui.Muted($"Not present on this system: {string.Join(", ", missing)}. This is normal on modified Windows builds; OUROBOROS hides tweaks that need them."));
        // The list virtualizes, so it must own its scrolling: put it in a grid row under the page header.
        var dp = (DockPanel)root;
        dp.Children.Remove(body);
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition());
        Grid.SetRow(_list, 1);
        grid.Children.Add(body);
        grid.Children.Add(_list);
        body.Margin = new Thickness(28, 0, 28, 8);
        _list.Margin = new Thickness(18, 0, 18, 12);
        dp.Children.Add(grid);
        Content = root;
        Changes.Changed += Reload;
        Unloaded += (_, _) => Changes.Changed -= Reload;
        Reload();
    }

    private void Reload()
    {
        var modified = AppState.Engine.Applied.Keys.Where(k => k.StartsWith(ServiceManager.Prefix))
            .Select(k => k.Split(':')[1]).ToHashSet(StringComparer.OrdinalIgnoreCase);
        _rows = ServiceManager.List(AppState.System, modified);
        Render();
    }

    private void Render()
    {
        var q = _search.Text.Trim();
        _list.ItemsSource = _rows
            .Where(r => q.Length == 0 || r.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || r.DisplayName.Contains(q, StringComparison.OrdinalIgnoreCase))
            .Where(r => !_knownOnly.IsChecked.GetValueOrDefault() || r.Info.Required != "Unknown")
            .Select(Row).ToList();
    }

    private UIElement Row(ServiceRow r)
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var left = new StackPanel();
        left.Children.Add(new TextBlock { Text = $"{r.DisplayName}", FontWeight = FontWeights.SemiBold });
        left.Children.Add(new TextBlock { Text = $"{r.Name} · {r.Status} · start: {r.StartType}", Style = Ui.St("MutedText") });
        left.Children.Add(new TextBlock { Text = r.Info.Purpose, Style = Ui.St("MutedText"), Margin = new Thickness(0, 2, 0, 4) });
        var badges = new WrapPanel();
        if (r.Info.Protected) badges.Children.Add(Ui.Badge("Protected", "Danger", "Windows or its security depends on this service."));
        if (r.Info.Required != "Unknown") badges.Children.Add(Ui.Badge(r.Info.Required, r.Info.Required == "Required" ? "Warning" : "Muted", "Whether this system needs it"));
        if (r.Info.Gaming != "Unknown") badges.Children.Add(Ui.Badge($"Gaming relevance: {r.Info.Gaming}", "Muted"));
        if (r.Info.Recommended != "Keep default") badges.Children.Add(Ui.Badge($"Suggested: {r.Info.Recommended}", "Accent"));
        if (r.Modified) badges.Children.Add(Ui.Badge("Changed by OUROBOROS", "Success"));
        left.Children.Add(badges);
        if (r.Info.SideEffects.Length > 0)
            left.Children.Add(new TextBlock { Text = "Side effects: " + r.Info.SideEffects, Style = Ui.St("MutedText"), Foreground = Ui.Br("Warning"), Margin = new Thickness(0, 4, 0, 0) });
        g.Children.Add(left);

        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
        if (r.Modified)
        {
            var id = AppState.Engine.Applied.Keys.First(k => k.StartsWith($"{ServiceManager.Prefix}{r.Name}:", StringComparison.OrdinalIgnoreCase));
            right.Children.Add(Ui.Button("Restore original", () => Changes.Restore([id])));
        }
        else if (!r.Info.Protected && r.StartType is not ("Boot" or "System" or "Unknown"))
        {
            var set = Ui.Button("Change start type…", () =>
            {
                var warn = r.Info.SideEffects.Length > 0 ? r.Info.SideEffects : null;
                var type = Dialog.Choose($"{r.DisplayName}",
                    $"{r.Info.Purpose}\n\nCurrent start type: {r.StartType}. The current value is saved and can be restored here or in the Restore Center.",
                    StartTypes.Select(s => (s, s == "AutomaticDelayed" ? "Automatic (delayed start)" : s)).ToList(), r.StartType, warn);
                if (type is null || type == r.StartType) return;
                if (ServiceManager.BlockReason(r.Name, type) is { } why) { Dialog.Info("Not allowed", why); return; }
                Changes.Apply([ServiceManager.Id(r.Name, type)]);
            });
            System.Windows.Automation.AutomationProperties.SetName(set, $"Change start type of {r.DisplayName}");
            right.Children.Add(set);
        }
        Grid.SetColumn(right, 1);
        g.Children.Add(right);
        return g;
    }
}
