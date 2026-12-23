using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using Ouroboros.App.Infrastructure;

namespace Ouroboros.App.Pages;

/// <summary>Three short screens on the first run: language, where to start, and that everything can be reverted.</summary>
public sealed class Welcome : UserControl
{
    private readonly Action<string> _setLanguage;
    private readonly Action<int?> _finish;
    private int _step;
    private int? _level = Optimizer.Basic;

    /// <param name="finish">Gets the chosen preset, or null to choose later.</param>
    public Welcome(Action<string> setLanguage, Action<int?> finish)
    {
        _setLanguage = setLanguage;
        _finish = finish;
        Background = Ui.Br("Bg");
        Render();
    }

    private void Render()
    {
        var body = new StackPanel();
        void Title(string title, string text)
        {
            body.Children.Add(new TextBlock { Text = title, Style = Ui.St("H1") });
            body.Children.Add(new TextBlock { Text = text, Style = Ui.St("MutedText"), FontSize = 13.5, Margin = new Thickness(0, 6, 0, 18) });
        }
        void Option(string name, string text, bool on, Action pick, FrameworkElement? icon = null)
        {
            var words = new StackPanel { Children = { new TextBlock { Text = name, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = Ui.Br("Text") } } };
            if (text.Length > 0) words.Children.Add(new TextBlock { Text = text, FontSize = 12.5, FontWeight = FontWeights.Normal, Foreground = Ui.Br("Muted"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            if (icon is not null) icon.Margin = new Thickness(0, 0, 14, 0);
            FrameworkElement face = icon is null ? words : new StackPanel { Orientation = Orientation.Horizontal, Children = { icon, words } };
            var b = new Button { Content = face, Style = Ui.St("NavRow"), Tag = on ? "on" : null, Background = Ui.Br("Surface"), Padding = icon is null ? new Thickness(20, 11, 16, 12) : new Thickness(20, 7, 16, 8), Margin = new Thickness(0, 0, 0, icon is null ? 8 : 5) };
            System.Windows.Automation.AutomationProperties.SetName(b, name);
            b.Click += (_, _) => { pick(); Render(); };
            body.Children.Add(b);
        }

        if (_step == 0)
        {
            Title(L.S("Choose the language", "Escolha o idioma"), L.S("You can change it later in the menu.", "Você pode mudar depois no menu."));
            foreach (var l in L.Languages) Option(l.Name, l.Country, l.Code == L.Code, () => _setLanguage(l.Code), LanguagePicker.Flag(l.Code, 22));
        }
        else if (_step == 1)
        {
            Title(L.S("Where do you want to start?", "Por onde deseja começar?"), L.S("You will see the list before anything changes.", "Você verá a lista antes de qualquer alteração."));
            var items = Optimizer.Items();
            foreach (var p in DashboardPage.Presets)
                Option($"{L.S(p.En, p.Pt)} ({Optimizer.Pending(items, p.Level).Count})", L.S(p.EnDesc, p.PtDesc), _level == p.Level, () => _level = p.Level);
            Option(L.S("Choose later", "Escolher depois"), L.S("Look around first.", "Conheça o programa primeiro."), _level is null, () => _level = null);
        }
        else
        {
            Title(L.S("Everything can be reverted", "Tudo pode ser revertido"),
                L.S("OUROBOROS saves the previous value before each change. Use Revert on the option, or Restore Center to undo everything.",
                    "O OUROBOROS guarda o valor anterior antes de cada alteração. Use Reverter na própria opção, ou a Central de Restauração para desfazer tudo."));
        }

        var dots = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        for (int i = 0; i < 3; i++) dots.Children.Add(new Ellipse { Width = 8, Height = 8, Margin = new Thickness(0, 0, 8, 0), Fill = Ui.Br(i == _step ? "Accent" : "Edge") });
        var next = Ui.Button(_step < 2 ? L.S("Next", "Avançar") : _level is null ? L.S("Start", "Começar") : L.S("View the list", "Ver a lista"),
            () => { if (_step == 2) { _finish(_level); return; } _step++; Render(); }, "Primary");
        next.IsDefault = true;
        DockPanel.SetDock(next, Dock.Right);
        var foot = new DockPanel { Margin = new Thickness(0, 14, 0, 0), LastChildFill = false, Children = { next } };
        if (_step > 0)
        {
            var back = Ui.Button(L.S("Back", "Voltar"), () => { _step--; Render(); }, "Ghost");
            back.Margin = new Thickness(0, 0, 8, 0);
            DockPanel.SetDock(back, Dock.Right);
            foot.Children.Add(back);
        }
        foot.Children.Add(dots);
        body.Children.Add(foot);
        var card = new Border { Child = body, Style = Ui.St("Panel"), Width = 480, Padding = new Thickness(28, 26, 28, 24), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        Content = new Grid { Children = { card } };
    }
}
