using System.Windows;
using System.Windows.Controls;
using Ouroboros.App.Infrastructure;
using Ouroboros.Core.Services;

namespace Ouroboros.App.Pages;

public sealed class ServicesPage : UserControl
{
    private readonly ListBox _list = new() { Style = Ui.St("Rows") };
    private readonly TextBox _search = new() { Width = 260 };
    private List<ServiceRow> _rows = [];

    public ServicesPage()
    {
        var (root, body, toolbar) = Ui.Page("Services",
            "Turn off only what you do not use. Each change can be undone, and none of them has been shown to raise FPS.", scroll: false);
        toolbar.Children.Add(new TextBlock { Text = "Search", Style = Ui.St("MutedText"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        toolbar.Children.Add(_search);
        _search.TextChanged += (_, _) => Render();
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
            // Only services OUROBOROS knows are safe to turn off, plus any it already changed.
            .Where(r => r.Info.Required == "Optional" || r.Modified)
            .OrderBy(r => r.StartType == "Disabled" && !r.Modified)   // what can still be turned off comes first
            .ThenByDescending(Suggested)
            .Select(Row).ToList();
    }

    private static string StartText(string t) => t switch
    {
        "Automatic" => L.S("Automatic", "Automático"), "AutomaticDelayed" => L.S("Automatic (delayed)", "Automático (atrasado)"),
        "Manual" => L.S("Manual", "Manual"), "Disabled" => L.S("Disabled", "Desativado"), _ => t
    };

    /// <summary>The catalog itself suggests a lower start type than the current one.</summary>
    private static bool Suggested(ServiceRow r) => r.Info.Recommended == "Disabled" ? r.StartType != "Disabled" : r.Info.Recommended == "Manual" && r.StartType is "Automatic" or "AutomaticDelayed";

    /// <summary>Turning it off would cut the only connection.</summary>
    private static bool OnlyConnection(ServiceRow r) => r.Name.Equals("WlanSvc", StringComparison.OrdinalIgnoreCase) && !AppState.Hardware.WiredActive;

    private UIElement Row(ServiceRow r)
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var left = new StackPanel();
        left.Children.Add(new TextBlock { Text = L.T(r.Info.Purpose), FontWeight = FontWeights.SemiBold });
        var running = r.Status == "Running";
        var off = r.StartType == "Disabled";
        left.Children.Add(new TextBlock
        {
            Text = $"{r.DisplayName} · {(running ? L.S("running", "rodando") : L.S("stopped", "parado"))} · {L.S("start", "início")}{(L.Code == "fr" ? " :" : ":")} {StartText(r.StartType)}",
            Style = Ui.St("MutedText"), Margin = new Thickness(0, 2, 0, 4)
        });
        var badges = new WrapPanel();
        if (r.Info.Gaming == "Medium") badges.Children.Add(Ui.Badge(L.S("Used by some games", "Usado por alguns jogos"), "Warning", L.T(r.Info.SideEffects), "E7FC"));
        if (r.Info.SideEffects.Length > 0) badges.Children.Add(Ui.Badge(L.S("Has side effects", "Tem efeito colateral"), "Muted", L.T(r.Info.SideEffects), "E946"));
        if (r.Modified) badges.Children.Add(Ui.Badge(L.S("Changed by OUROBOROS", "Alterado pelo OUROBOROS"), "Success", null, "E73E"));
        left.Children.Add(badges);
        g.Children.Add(left);

        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (r.Modified)
        {
            var id = AppState.Engine.Applied.Keys.First(k => k.StartsWith($"{ServiceManager.Prefix}{r.Name}:", StringComparison.OrdinalIgnoreCase));
            right.Children.Add(Ui.Button(L.S("Restore", "Restaurar"), () => Changes.Restore([id])));
        }
        else if (!off && (r.Info.KeepOn || OnlyConnection(r))) right.Children.Add(new TextBlock { Text = L.S("Keep it on", "Deixe ligado"), ToolTip = L.T(r.Info.SideEffects), Style = Ui.St("MutedText"), VerticalAlignment = VerticalAlignment.Center });
        else if (!off && !r.Info.Protected && r.StartType is not ("Boot" or "System" or "Unknown"))
        {
            // Turning off = the catalog's suggestion when it is Manual (starts only when needed), otherwise Disabled.
            var target = r.Info.Recommended == "Manual" && r.StartType != "Manual" ? "Manual" : "Disabled";
            var set = Ui.Button(target == "Manual" ? L.S("Start only when needed", "Só quando precisar") : L.S("Turn off", "Desligar"), () =>
            {
                if (r.Info.SideEffects.Length > 0 && !Dialog.Confirm(L.T(r.Info.Purpose), L.T(r.Info.SideEffects) + "\n\n" +
                    L.S("You can undo it here or in the Restore Center.", "Você pode desfazer aqui ou na Central de restauração."))) return;
                if (ServiceManager.BlockReason(r.Name, target) is { } why) { Dialog.Info(L.S("Not allowed", "Não permitido"), why); return; }
                Changes.Apply([ServiceManager.Id(r.Name, target)]);
            }, Suggested(r) ? "Primary" : null);   // orange only where turning it off is suggested
            System.Windows.Automation.AutomationProperties.SetName(set, r.DisplayName);
            right.Children.Add(set);
        }
        else if (off) right.Children.Add(new TextBlock { Text = L.S("Already off", "Já desligado"), Style = Ui.St("MutedText"), VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(right, 1);
        g.Children.Add(right);
        return g;
    }
}
