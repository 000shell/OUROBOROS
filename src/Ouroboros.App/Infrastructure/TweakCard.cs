using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Ouroboros.Core.Engine;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.App.Infrastructure;

/// <summary>One tweak: name, one short line, Apply and a quiet Revert. Anything the user must know first is a small icon with a tooltip.</summary>
public sealed class TweakCard : Border
{
    /// <summary>Height of a card with its margin.</summary>
    public const double Row = 184;

    private readonly CardIcon _icon;
    private readonly Button _apply, _revert;
    private readonly StackPanel _signals = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
    private readonly TranslateTransform _sheen = new(-1.2, 0);
    private readonly Border _shine;
    private bool _on;

    public TweakDefinition Tweak { get; }
    public bool Applied => AppState.Engine.IsApplied(Tweak.Id);
    public Button ApplyButton => _apply;
    public Button RevertButton => _revert;
    public TextBlock NameText { get; }
    public TextBlock LineText { get; }
    /// <summary>The gear, only on the two key repeat cards.</summary>
    public Button? Gear { get; private set; }
    public KeyRepeatPanel? GearPanel { get; private set; }

    /// <param name="tall">Icon above the text, for the narrow columns next to the mouse.</param>
    public TweakCard(TweakDefinition t, bool tall = false)
    {
        Tweak = t;
        Background = Ui.Br("Surface");
        BorderBrush = Ui.Br("Line");
        BorderThickness = new(1);
        CornerRadius = new(14);
        Margin = new(0, 0, 14, 14);
        Height = tall ? double.NaN : Row - 14;
        _shine = new Border
        {
            CornerRadius = new(13), IsHitTestVisible = false, Opacity = 0,
            Background = new LinearGradientBrush
            {
                StartPoint = new(0, 0), EndPoint = new(1, 0.25), RelativeTransform = _sheen,
                GradientStops = { new(Colors.Transparent, 0), new(Ui.Tint("Accent", 0x4A).Color, 0.5), new(Colors.Transparent, 1) }
            }
        };

        var g = new Grid { Margin = new(22, 20, 16, 18) };
        g.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new());
        g.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        g.RowDefinitions.Add(new() { Height = GridLength.Auto });
        g.RowDefinitions.Add(new() { Height = GridLength.Auto });
        g.RowDefinitions.Add(new());
        if (tall) g.RowDefinitions.Insert(0, new() { Height = GridLength.Auto });
        int first = tall ? 1 : 0, column = tall ? 0 : 1;
        void Put(UIElement e, int row, int col, int span = 1, int rows = 1)
        {
            Grid.SetRow(e, row);
            Grid.SetColumn(e, col);
            Grid.SetColumnSpan(e, span);
            Grid.SetRowSpan(e, rows);
            g.Children.Add(e);
        }

        _icon = new CardIcon(Ui.TweakGlyph(t), CardIcon.MotionFor(t.Id)) { Margin = tall ? default : new(0, 0, 18, 0) };
        Put(_icon, 0, 0, rows: tall ? 1 : 3);
        NameText = new TextBlock
        {
            Text = L.T(t.Name), FontSize = 18, FontWeight = FontWeights.SemiBold, Margin = new(0, tall ? 18 : 0, 0, 0),
            MaxHeight = 50, TextTrimming = TextTrimming.CharacterEllipsis
        };
        LineText = new TextBlock
        {
            Text = L.T(t.Summary.Length > 0 ? t.Summary : t.Description), FontSize = 13.5, Foreground = Ui.Br("Muted"), Margin = new(0, 5, 0, 0),
            MaxHeight = tall ? 78 : 40, TextTrimming = TextTrimming.CharacterEllipsis
        };
        if (NameText.Text.Length > 48) NameText.ToolTip = NameText.Text;   // device names can be long
        Put(NameText, first, column, tall ? 3 : 1);
        Put(LineText, first + 1, column, tall ? 3 : 2);
        Put(_signals, 0, 2);
        if (t.Drawbacks.Length > 0) LineText.ToolTip = Ui.Tip(L.S("Possible disadvantage", "Possível desvantagem"), L.T(t.Drawbacks));

        _apply = Ui.Button("", OnApply, "Primary");
        _apply.MinWidth = 116;
        _revert = Ui.Button(L.S("Revert", "Reverter"), () => Changes.Restore([t.Id]), "Ghost");
        _revert.Margin = new(6, 0, 0, 0);
        AutomationProperties.SetName(_revert, L.S("Revert ", "Reverter ") + L.T(t.Name));
        Put(new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom, Children = { _apply, _revert } }, first + 2, column, tall ? 3 : 2);
        Child = new Grid { Children = { _shine, g } };

        MouseEnter += (_, _) => { BorderBrush = Ui.Br("Edge"); _icon.Nod(); };
        MouseLeave += (_, _) => BorderBrush = Ui.Br("Line");
        Refresh(false);
    }

    private enum Act { Apply, Update, Switch, None }
    private Act _act;

    private void OnApply()
    {
        if (_act == Act.Update) Changes.Update(Tweak.Id);
        else if (_act == Act.Switch) Changes.Switch(Tweak.Id);
        else if (_act == Act.Apply) Changes.Apply([Tweak.Id]);
    }

    /// <summary>Reads the state again. Returns true when it changed between applied and not applied.</summary>
    public bool Refresh(bool animate)
    {
        var engine = AppState.Engine;
        var applied = engine.IsApplied(Tweak.Id);
        var ev = engine.Evaluate(Tweak.Id);
        var set = !applied && engine.IsInTargetState(Tweak.Id);
        var changed = applied != _on;
        _on = applied;

        string text;
        object? tip = null;
        if (applied && engine.NeedsUpdate(Tweak.Id))
            (_act, text, tip) = (Act.Update, L.S("Update", "Atualizar"), Ui.Tip(L.S("Improved in this version", "Melhorado nesta versão"), L.S("It now changes more settings, to work on newer Windows.", "Agora altera mais configurações, para funcionar em versões novas do Windows.")));
        else if (applied) (_act, text) = (Act.None, L.S("Applied", "Aplicado"));
        else if (ev.State == Compatibility.BlockedByConflict)
        {
            var others = string.Join(", ", engine.AppliedConflicts(Tweak.Id).Select(o => $"\"{L.T(o.Name)}\""));
            (_act, text, tip) = (Act.Switch, L.S("Switch", "Trocar"), Ui.Tip(L.S("Only one can be active", "Apenas um pode ficar ativo"), L.S($"Reverts {others} and applies this one.", $"Reverte {others} e aplica este.")));
        }
        else if (!TweakEngine.IsApplicable(ev.State)) (_act, text, tip) = (Act.None, L.S("Not available", "Indisponível"), Ui.Tip(L.S("Not available on this PC", "Indisponível neste PC"), L.T(ev.Reason)));
        else if (set) (_act, text, tip) = (Act.None, L.S("Already active", "Já ativo"), Ui.Tip(L.S("Nothing to change", "Nada a alterar"), L.S("Windows already uses this value.", "O Windows já utiliza este valor.")));
        else (_act, text) = (Act.Apply, L.S("Apply", "Aplicar"));

        _apply.Content = text;
        _apply.ToolTip = tip;
        AutomationProperties.SetName(_apply, $"{text}: {L.T(Tweak.Name)}");
        var idle = _act == Act.None;
        _apply.IsHitTestVisible = !idle || tip is not null;
        _apply.Focusable = !idle;
        _apply.Cursor = idle ? System.Windows.Input.Cursors.Arrow : System.Windows.Input.Cursors.Hand;
        _apply.Background = idle ? Ui.Br(applied ? "AccentDim" : "Raised") : Ui.Br("Accent");
        _apply.Foreground = idle ? Ui.Br(applied ? "AccentHover" : "Muted") : Ui.Br("OnAccent");
        _revert.IsEnabled = applied;
        _revert.Visibility = applied ? Visibility.Visible : Visibility.Hidden;

        Signals(engine, applied || set);
        if (changed || !animate) _icon.Set(applied, animate && changed);
        if (changed && animate && applied && Anim.Enabled)
        {
            Anim.Pulse(_shine, OpacityProperty, 1, 0, 90, 620);
            _sheen.BeginAnimation(TranslateTransform.XProperty, Anim.To(1.2, 640, from: -1.2, ease: Anim.InOut));
        }
        if (changed && animate && applied) Anim.Appear(_revert, Anim.Entrance.Sides, 160, true);
        return changed;
    }

    private void Signals(TweakEngine engine, bool done)
    {
        _signals.Children.Clear();
        var t = Tweak;
        if (!done && Optimizer.IsRecommended(t))
            _signals.Children.Add(Signal("E735", "Accent", L.S("Recommended", "Recomendado"), L.S("Suitable for this PC. It can be reverted at any time.", "Adequado para este PC. Pode ser revertido a qualquer momento.")));
        if (t.LabFps >= TweakDefinition.LabNoise)
        {
            var gain = new Border
            {
                CornerRadius = new(8), Padding = new(8, 3, 8, 4), Margin = new(4, 0, 0, 0), Background = Ui.Br("AccentDim"), VerticalAlignment = VerticalAlignment.Top,
                Child = new TextBlock { Text = L.S($"+{Math.Round(t.LabFps.Value)}% FPS", $"+{Math.Round(t.LabFps.Value)}% de FPS"), FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Ui.Br("AccentHover") },
                ToolTip = Ui.Tip(L.S("Measured on one PC", "Medido em um PC"), L.T(t.Lab ?? "") + L.S(" The result changes from PC to PC.", " O resultado varia de um PC para outro."))
            };
            _signals.Children.Add(gain);
        }
        if (Caution(t) is { } caution) _signals.Children.Add(Signal("E783", "Danger", L.S("Before applying", "Antes de aplicar"), caution));
        if (t.AntiCheatNote is not null)
            _signals.Children.Add(Signal("E7BA", "Warning", L.S("Attention: anti-cheat", "Atenção: anti-cheat"), L.T(t.AntiCheatNote)));
        if (t.RequiresRestart)
            _signals.Children.Add(Signal("E777", "Muted", L.S("Restart required", "Requer reinicialização"), L.S("The change takes effect after the PC restarts.", "A alteração terá efeito após reiniciar o computador.")));
        if (t.Id is not (KeyRepeat.Fast or KeyRepeat.Turbo)) return;
        if (Gear is null)
        {
            Gear = Ui.Button("\uE713", () => { }, "Ghost");
            Gear.FontFamily = Ui.IconFont;
            Gear.FontSize = 17;
            Gear.FontWeight = FontWeights.Normal;
            Gear.Width = Gear.Height = 32;
            Gear.Padding = new(0);
            Gear.Margin = new(2, -4, 0, -4);
            Gear.VerticalAlignment = VerticalAlignment.Top;
            Gear.ToolTip = L.S("Adjust key repeat", "Ajustar repetição");
            AutomationProperties.SetName(Gear, L.S("Adjust: ", "Ajustar: ") + L.T(t.Name));
            GearPanel = new KeyRepeatPanel(t.Id, Gear);
        }
        _signals.Children.Add(Gear);
    }

    /// <summary>What the user should weigh first, or null for the many tweaks without anything to weigh.</summary>
    private static string? Caution(TweakDefinition t)
    {
        if (t.SecurityWarning is not null) return L.T(t.SecurityWarning);
        if (t.LabWorse && t.Lab is not null) return L.S("It lowered performance in our test. ", "Reduziu o desempenho no nosso teste. ") + L.T(t.Lab);
        if (t.UsesMoreBattery && AppState.Hardware.IsLaptop) return L.S("It shortens battery time on this laptop.", "Reduz a duração da bateria neste notebook.");
        return t.Risk == Risk.Low ? null : L.T(t.Drawbacks);
    }

    private static Border Signal(string glyph, string tone, string title, string text)
    {
        var b = new Border
        {
            Width = 32, Height = 32, CornerRadius = new(8), Background = Brushes.Transparent, Margin = new(2, -4, 0, -4), VerticalAlignment = VerticalAlignment.Top, ToolTip = Ui.Tip(title, text),
            Child = new TextBlock { Text = ((char)Convert.ToInt32(glyph, 16)).ToString(), FontFamily = Ui.IconFont, FontSize = 16, Foreground = Ui.Br(tone), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        };
        ToolTipService.SetInitialShowDelay(b, 120);
        ToolTipService.SetShowDuration(b, 60000);
        AutomationProperties.SetName(b, $"{title}. {text}");
        b.MouseEnter += (_, _) => b.Background = Ui.Br("Raised");
        b.MouseLeave += (_, _) => b.Background = Brushes.Transparent;
        return b;
    }
}
