using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace Ouroboros.App.Infrastructure;

/// <summary>Opened by the gear of a key repeat card: how long to wait and how fast to repeat. Applied at once when the tweak is on.</summary>
public sealed class KeyRepeatPanel : Popup
{
    public Slider Delay { get; }
    public Slider Speed { get; }
    public Button Defaults { get; }
    /// <summary>The user stopped moving a slider and the new values are in place.</summary>
    public event Action? Chosen;

    private readonly string _id;
    private readonly DispatcherTimer _settle = new() { Interval = TimeSpan.FromMilliseconds(220) };
    private DateTime _closed;

    public KeyRepeatPanel(string id, Button gear)
    {
        _id = id;
        PlacementTarget = gear;
        Placement = PlacementMode.Bottom;
        HorizontalOffset = -428;
        VerticalOffset = 4;
        StaysOpen = false;
        AllowsTransparency = true;
        PopupAnimation = PopupAnimation.Fade;
        Closed += (_, _) => _closed = DateTime.Now;
        gear.Click += (_, _) =>
        {
            if ((DateTime.Now - _closed).TotalMilliseconds < 250) return;   // the same click that closed it
            IsOpen = true;
            Delay!.Focus();
        };
        _settle.Tick += (_, _) => { _settle.Stop(); Commit(); };

        var k = AppState.Settings.KeyRepeat;
        var fast = id == KeyRepeat.Fast;
        string PerSecond(double rate) => L.S($"{rate:0} per second", $"{rate:0} por segundo");
        var body = new StackPanel();
        body.Children.Add(new TextBlock { Text = L.S("Adjust key repeat", "Ajustar repetição"), FontSize = 18, FontWeight = FontWeights.SemiBold });
        Delay = Row(body, L.S("Delay before repeating", "Espera até começar a repetir"), fast ? 0 : 150, fast ? 3 : 500, fast ? 1 : 10, fast ? k.FastDelay : k.TurboDelay,
            v => $"{(fast ? KeyRepeat.FastDelayMs(v) : v):0} ms", L.S("Short", "Curta"), L.S("Long", "Longa"));
        // Filter Keys counts in milliseconds between repeats; the slider goes the other way so that right is always faster.
        Speed = Row(body, L.S("Repeat speed", "Velocidade da repetição"), fast ? 0 : -32, fast ? 31 : -10, 1, fast ? k.FastSpeed : -k.TurboInterval,
            v => PerSecond(fast ? KeyRepeat.FastRate(v) : 1000 / -v), L.S("Slow", "Lenta"), L.S("Fast", "Rápida"));
        Defaults = Ui.Button(L.S("Restore recommended values", "Restaurar valores recomendados"), () =>
        {
            var d = new KeyRepeat();
            Delay.Value = fast ? d.FastDelay : d.TurboDelay;
            Speed.Value = fast ? d.FastSpeed : -d.TurboInterval;
        }, "Ghost");
        Defaults.Margin = new(-10, 16, 0, -4);
        body.Children.Add(Defaults);
        Child = new Border { Width = 460, CornerRadius = new(16), BorderThickness = new(1), Padding = new(26, 22, 26, 18), Background = Ui.Br("Raised"), BorderBrush = Ui.Br("Edge"), Child = body };
    }

    private Slider Row(StackPanel body, string name, double min, double max, double step, double value, Func<double, string> show, string left, string right)
    {
        var number = new TextBlock { Text = show(value), FontSize = 22, FontWeight = FontWeights.SemiBold, Foreground = Ui.Br("Accent"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
        body.Children.Add(new Grid { Margin = new(0, 22, 0, 8), Children = { new TextBlock { Text = name, FontSize = 14.5, VerticalAlignment = VerticalAlignment.Bottom, Margin = new(0, 0, 0, 3) }, number } });
        var s = new Slider { Minimum = min, Maximum = max, Value = value, TickFrequency = step, SmallChange = step, LargeChange = step, IsSnapToTickEnabled = true, IsMoveToPointEnabled = true };
        AutomationProperties.SetName(s, name);
        s.ValueChanged += (_, e) => { number.Text = show(e.NewValue); _settle.Stop(); _settle.Start(); };
        s.PreviewMouseWheel += (_, e) => { s.Value += Math.Sign(e.Delta) * step; e.Handled = true; };
        Button Step(string sign, string label, int way)
        {
            var b = Ui.Button(sign, () => s.Value += way * step);
            b.Width = b.Height = 34;
            b.Padding = new(0);
            b.FontSize = 18;
            b.Background = Ui.Br("Edge");
            b.Margin = way < 0 ? new(0, 0, 10, 0) : new(10, 0, 0, 0);
            AutomationProperties.SetName(b, $"{name}: {label}");
            DockPanel.SetDock(b, way < 0 ? Dock.Left : Dock.Right);
            return b;
        }
        body.Children.Add(new DockPanel { Children = { Step("−", L.S("less", "menos"), -1), Step("+", L.S("more", "mais"), 1), s } });
        TextBlock Small(string t, HorizontalAlignment at) => new() { Text = t, FontSize = 12, Foreground = Ui.Br("Muted"), HorizontalAlignment = at };
        body.Children.Add(new Grid { Margin = new(44, 2, 44, 0), Children = { Small(left, HorizontalAlignment.Left), Small(right, HorizontalAlignment.Right) } });
        return s;
    }

    private void Commit()
    {
        var k = AppState.Settings.KeyRepeat;
        if (_id == KeyRepeat.Fast) (k.FastDelay, k.FastSpeed) = ((int)Delay.Value, (int)Speed.Value);
        else (k.TurboDelay, k.TurboInterval) = ((int)Delay.Value, (int)-Speed.Value);
        k.SetTargets(AppState.Engine);
        AppState.SaveSettings();
        try { if (AppState.Engine.IsApplied(_id)) AppState.Engine.Reapply(_id); }
        catch (Exception e) { AppState.Log($"key repeat values: {e.Message}"); Dialog.Info("A change failed", e.Message); }
        Chosen?.Invoke();
        Changes.NotifyChanged();   // "already active" depends on the chosen values
    }
}

/// <summary>Hold a key here: shows the delay and the speed Windows really uses, measured from the key events.</summary>
public sealed class KeyRepeatTest : StackPanel
{
    private readonly TextBlock _result = new() { FontSize = 13.5, Width = 190, Margin = new(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
    private readonly Stopwatch _clock = new();
    private Key _key;
    private int _repeats;
    private double _first;

    public TextBox Box { get; } = new() { FontSize = 14, Height = 38, Width = 310, Padding = new(12, 0, 12, 0), VerticalContentAlignment = VerticalAlignment.Center, MaxLength = 400 };
    public (double Delay, double Rate) Measured { get; private set; }

    public KeyRepeatTest()
    {
        Orientation = Orientation.Horizontal;
        AutomationProperties.SetName(Box, L.S("Test key repeat", "Testar a repetição de teclas"));
        var hint = new TextBlock { Text = L.S("Hold a key here to test the speed", "Mantenha uma tecla pressionada para testar"), FontSize = 13.5, Foreground = Ui.Br("Muted"), Margin = new(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
        Children.Add(new Grid { Children = { Box, hint } });
        Children.Add(_result);
        Box.TextChanged += (_, _) =>
        {
            hint.Visibility = Box.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden;
            if (Box.Text.Length < 300) return;
            Box.Text = Box.Text[^40..];
            Box.CaretIndex = Box.Text.Length;
        };
        Box.PreviewKeyDown += (_, e) => Down(e.Key, e.IsRepeat, _clock.Elapsed.TotalMilliseconds);
        Box.PreviewKeyUp += (_, _) => _key = Key.None;
        Box.LostKeyboardFocus += (_, _) => _key = Key.None;
    }

    /// <param name="ms">Time since the key went down.</param>
    public void Down(Key key, bool repeat, double ms)
    {
        if (!repeat || key != _key)
        {
            _key = key;
            _repeats = 0;
            _clock.Restart();
            return;
        }
        if (_repeats++ == 0) _first = ms;
        if (_repeats < 5 || ms - _first < 120) return;
        Measured = (_first, (_repeats - 1) / (ms - _first) * 1000);
        _result.Text = L.S($"{Measured.Delay:0} ms, {Measured.Rate:0} per second", $"{Measured.Delay:0} ms, {Measured.Rate:0} por segundo");
    }
}
