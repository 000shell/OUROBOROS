using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Ouroboros.App.Infrastructure;

namespace Ouroboros.App.Stages;

/// <summary>
/// The drawn keyboard. Real keys press the drawn ones, the light follows the pointer over the keys, and every keyboard tweak
/// plays its own scene when it is applied. Only the pointer on the keyboard itself lights keys, never the cards below.
/// </summary>
public sealed class KeyboardStage : Canvas
{
    private sealed record Cap(ScaleTransform Press, Image Light, double X, double Y, double HalfBar)
    {
        /// <summary>Distance to the key, measured to its bar and not its center, so wide keys react along their whole width.</summary>
        public double To(double x, double y) => Math.Sqrt(Math.Pow(Math.Max(0, Math.Abs(X - x) - HalfBar), 2) + Math.Pow(Y - y, 2));
    }

    private const double W = 1920, H = 700;
    private static readonly FontFamily Icons = new("Segoe Fluent Icons, Segoe MDL2 Assets");

    private readonly Dictionary<string, Cap> _caps = [];
    private readonly Dictionary<Key, string> _byKey = [];
    private readonly HashSet<string> _down = [];
    private readonly Image _glow;
    private readonly Canvas _front = new() { IsHitTestVisible = false };
    private CancellationTokenSource? _scene;
    private double _rest = 0.12;
    private string? _under;
    private static int _entrances, _undos;

    /// <summary>Delay (ms) and repeats per second to show for a key repeat tweak.</summary>
    public Func<string, (double Delay, double Rate)> Rhythm { get; set; } = id => AppState.Settings.KeyRepeat.Of(id);
    public bool Busy => _scene is not null;
    public double LightOf(string key) => _caps[key].Light.Opacity;
    public double RestLevel => _rest;

    public KeyboardStage()
    {
        Width = W;
        Height = H;
        Background = Brushes.Transparent;
        Children.Add(new Image { Source = StageArt.Picture("keyboard.png"), Width = W });
        Children.Add(_glow = new Image { Source = StageArt.Light("keyboard_glow.png"), Width = W, Opacity = 0 });
        foreach (var k in StageArt.Layout("keyboard.json").GetProperty("keys").EnumerateArray())
        {
            double N(string p) => k.GetProperty(p).GetDouble();
            string id = k.GetProperty("id").GetString()!;
            double x = N("x"), y = N("y"), w = N("w"), h = N("h");
            var press = new ScaleTransform(1, 1, w / 2, h / 2);
            var light = new Image { Source = StageArt.Light($"k/{id}_g.png"), Width = w, Height = h, Opacity = 0 };
            Children.Add(new Canvas { RenderTransform = press, Children = { new Image { Source = StageArt.Picture($"k/{id}_n.png"), Width = w, Height = h }, light } }.At(x, y));
            _caps[id] = new(press, light, x + w / 2, y + h / 2, Math.Max(0, w / 2 - 60));
            if (Enum.TryParse<Key>(id, out var key)) _byKey.TryAdd(key, id);
        }
        Children.Add(_front);
    }

    // ---------- real keys ----------

    public void RealKey(KeyEventArgs e, bool down)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (!_byKey.TryGetValue(key, out var id) || (down ? !_down.Add(id) : !_down.Remove(id))) return;
        Set(id, down);
    }

    public void ReleaseAll()
    {
        foreach (var id in _down.ToArray()) { _down.Remove(id); Set(id, false); }
    }

    private void Set(string id, bool down, double ms = 55)
    {
        var c = _caps[id];
        Sink(c, down ? 0.9 : 1, down ? ms : ms * 2.4);
        Anim.Go(c.Light, OpacityProperty, down ? 1 : _rest, down ? 40 : 320);
    }

    private static void Sink(Cap c, double scale, double ms)
    {
        Anim.Go(c.Press, ScaleTransform.ScaleXProperty, scale, ms);
        Anim.Go(c.Press, ScaleTransform.ScaleYProperty, scale, ms);
    }

    // ---------- light under the pointer ----------

    protected override void OnMouseMove(MouseEventArgs e) => Pointer(e.GetPosition(this));
    protected override void OnMouseLeave(MouseEventArgs e) => Pointer(null);

    public void Pointer(Point? at)
    {
        if (Busy) return;
        string? under = null;
        if (at is { } p)
        {
            var near = _caps.MinBy(c => c.Value.To(p.X, p.Y));
            if (near.Value.To(p.X, p.Y) < 75) under = near.Key;
        }
        if (under == _under) return;
        if (_under is { } before && !_down.Contains(before)) Anim.Go(_caps[before].Light, OpacityProperty, _rest, 750);
        _under = under;
        if (under is null) return;
        var hot = _caps[under];
        foreach (var (id, c) in _caps)
        {
            if (id == under) { Anim.Go(c.Light, OpacityProperty, 1, 70); continue; }
            double d = c.To(hot.X, hot.Y), near = 1 - d / 340;
            if (near > 0 && _rest + near * 0.95 > c.Light.Opacity && !_down.Contains(id))
                Anim.Pulse(c.Light, OpacityProperty, Math.Min(1, _rest + near * 0.95), _rest, 90, 650, d / 3);
        }
    }

    // ---------- waves of light ----------

    private enum Sweep { FromPoint, Right, Left, Down, OutFromCenter, InFromEdges, Spiral, Rain }

    private void Wave(Sweep how, double x = W / 2, double y = H / 2, double peak = 1)
    {
        var rnd = new Random();
        foreach (var (id, c) in _caps)
        {
            double dx = c.X - x, dy = (c.Y - y) * 1.3, far = Math.Sqrt(dx * dx + dy * dy);
            double delay = how switch
            {
                Sweep.FromPoint => far / 1.9,
                Sweep.Right => c.X / 2.6,
                Sweep.Left => (W - c.X) / 2.6,
                Sweep.Down => c.Y * 0.95 + rnd.Next(60),
                Sweep.OutFromCenter => Math.Abs(c.X - W / 2) / 1.5,
                Sweep.InFromEdges => (W / 2 - Math.Abs(c.X - W / 2)) / 1.5,
                Sweep.Spiral => (Math.Atan2(dy, dx) + Math.PI) / (2 * Math.PI) * 620 + far / 6,
                _ => rnd.Next(620)
            };
            if (!_down.Contains(id)) Anim.Pulse(c.Light, OpacityProperty, peak, _rest, 110, 420, delay);
        }
        Anim.Pulse(_glow, OpacityProperty, 0.95, _rest, 380, 700);
    }

    private void Dim(double to = 0.08) { foreach (var c in _caps.Values) Anim.Go(c.Light, OpacityProperty, to, 160); }

    private void Rest()
    {
        foreach (var (id, c) in _caps)
        {
            if (_down.Contains(id)) continue;
            Sink(c, 1, 90);
            Anim.Go(c.Light, OpacityProperty, _rest, 220);
        }
        Anim.Go(_glow, OpacityProperty, _rest, 300);
    }

    // ---------- scenes ----------

    /// <summary>The page opened. <paramref name="share"/> is the part of the keyboard tweaks in place: it sets the resting light.</summary>
    public void Enter(double share)
    {
        Clear();
        _under = null;
        _rest = 0.12 + 0.4 * share;
        if (!Anim.Enabled) { Rest(); return; }
        Sweep[] ways = [Sweep.Right, Sweep.OutFromCenter, Sweep.Spiral, Sweep.Down, Sweep.Rain, Sweep.InFromEdges];
        Wave(ways[_entrances++ % ways.Length]);
    }

    public void Clear()
    {
        _scene?.Cancel();
        _scene = null;
        _front.Children.Clear();
        Rest();
    }

    public async void Play(string tweakId, bool applied, double share)
    {
        Clear();
        _under = null;
        _rest = 0.12 + 0.4 * share;
        Rest();
        if (!Anim.Enabled) return;
        var run = _scene = new CancellationTokenSource();
        try { await (applied ? Scene(tweakId, run.Token) : Undo(run.Token)); }
        catch (OperationCanceledException) { return; }
        if (_scene != run) return;
        _scene = null;
        _front.Children.Clear();
        Rest();
    }

    private Task Scene(string id, CancellationToken c) => id switch
    {
        KeyRepeat.Fast => RepeatInBalloon("A", "a", Rhythm(id), c),
        KeyRepeat.Turbo => RepeatAsStream("D", "d", Rhythm(id), c),
        "input.stickykeys.shortcut-off" => FiveTaps(c),
        "input.filterkeys.shortcut-off" => HeldShift(c),
        "input.togglekeys.shortcut-off" => MutedBeep(c),
        "input.language-hotkey.off" => LanguageFlip(c),
        "input.highcontrast.shortcut-off" => ContrastSweep(c),
        "input.narrator.shortcut-off" => SilentVoice(c),
        _ => Simple(c)
    };

    private async Task Simple(CancellationToken c) { Wave(Sweep.OutFromCenter); await Task.Delay(1100, c); }

    private async Task Undo(CancellationToken c)
    {
        int way = _undos++ % 3;
        foreach (var k in _caps.Values)
        {
            double delay = way switch { 0 => (W - k.X) / 5, 1 => Math.Abs(k.X - W / 2) / 2.6, _ => (H - k.Y) * 0.6 };
            Anim.Pulse(k.Light, OpacityProperty, 0.03, _rest, 150, 300, delay);
        }
        await Task.Delay(850, c);
    }

    /// <summary>Letters pile up in a balloon with the rhythm Windows will use: first letter, wait, then repeats.</summary>
    private async Task RepeatInBalloon(string key, string letter, (double Delay, double Rate) r, CancellationToken c)
    {
        var cap = _caps[key];
        var text = new TextBlock { FontSize = 46, FontWeight = FontWeights.SemiBold, FontFamily = new("Cascadia Mono, Consolas"), Text = letter };
        var balloon = new Border
        {
            Background = Ui.Br("Bg"), BorderBrush = Ui.Br("Accent"), BorderThickness = new(2), CornerRadius = new(16), Padding = new(24, 8, 24, 12),
            Height = 82, MinWidth = 90, Child = text
        }.At(cap.X - 45, cap.Y - 175);
        _front.Children.Add(balloon);
        Set(key, true, 14);
        await Task.Delay((int)r.Delay, c);
        var clock = Stopwatch.StartNew();
        for (int n = 0; clock.ElapsedMilliseconds < 1500 && n < 40; await Task.Delay(8, c))
        {
            int due = Math.Min(40, (int)(clock.Elapsed.TotalSeconds * r.Rate));
            if (due == n) continue;
            n = due;
            text.Text = string.Concat(Enumerable.Repeat(letter, n + 1));
            Sink(cap, n % 2 == 0 ? 0.9 : 0.94, 12);
        }
        Wave(Sweep.FromPoint, cap.X, cap.Y);
        Set(key, false);
        await Task.Delay(650, c);
        Anim.Go(balloon, OpacityProperty, 0, 260);
        await Task.Delay(280, c);
    }

    /// <summary>Too fast for a balloon: the letters fly off across the keyboard, one per repeat.</summary>
    private async Task RepeatAsStream(string key, string letter, (double Delay, double Rate) r, CancellationToken c)
    {
        var cap = _caps[key];
        Dim();
        void Shoot(int n)
        {
            var move = new TranslateTransform();
            var t = new TextBlock { Text = letter, FontSize = 44, FontWeight = FontWeights.Bold, Foreground = Ui.Br("Accent"), RenderTransform = move, Opacity = 0 }.At(cap.X - 12, cap.Y - 66);
            _front.Children.Add(t);
            double angle = -0.9 + n * 0.618 % 1 * 1.1;   // spread evenly, never twice the same way
            Anim.Pulse(t, OpacityProperty, 1, 0, 60, 620);
            Anim.Go(move, TranslateTransform.XProperty, Math.Cos(angle) * 1050, 680);
            Anim.Go(move, TranslateTransform.YProperty, Math.Sin(angle) * 330, 680);
        }
        Shoot(0);
        Set(key, true, 14);
        await Task.Delay((int)r.Delay, c);
        var clock = Stopwatch.StartNew();
        for (int n = 0; clock.ElapsedMilliseconds < 1200; await Task.Delay(8, c))
        {
            int due = (int)(clock.Elapsed.TotalSeconds * r.Rate);
            for (; n < due; n++) Shoot(n + 1);
            Sink(cap, due % 2 == 0 ? 0.88 : 0.95, 10);
        }
        Wave(Sweep.Right);
        Set(key, false);
        await Task.Delay(900, c);
    }

    /// <summary>Shift five times: each tap counts, and the Windows prompt is closed by the ring as soon as it opens.</summary>
    private async Task FiveTaps(CancellationToken c)
    {
        var cap = _caps["LeftShift"];
        Dim();
        for (int i = 0; i < 5; i++)
        {
            Set("LeftShift", true, 40);
            Circle(cap.X, cap.Y, 40, 150, 420);
            var dot = new Ellipse { Width = 22, Height = 22, Fill = Ui.Br("Accent") }.At(cap.X - 78 + i * 34, cap.Y - 118);
            _front.Children.Add(dot);
            Anim.Pop(dot, from: 0.2, ms: 240);
            await Task.Delay(85, c);
            Set("LeftShift", false, 40);
            await Task.Delay(75, c);
        }
        var closed = Prompt(L.S("Sticky Keys?", "Teclas de Aderência?"), 430, 270, c);
        await Task.Delay(1020, c);
        Wave(Sweep.FromPoint, 430, 270);
        await closed;
    }

    /// <summary>Right Shift held: the eight second count fills up around the key and breaks before the prompt can open.</summary>
    private async Task HeldShift(CancellationToken c)
    {
        var cap = _caps["RightShift"];
        Dim();
        Set("RightShift", true);
        var ring = Arc(cap.X, cap.Y - 150, 96, 12);
        var count = new TextBlock { FontSize = 40, FontWeight = FontWeights.SemiBold, Width = 96, TextAlignment = TextAlignment.Center }.At(cap.X - 48, cap.Y - 178);
        _front.Children.Add(count);
        Anim.Go(ring, Shape.StrokeDashOffsetProperty, 0.8, 1250, ease: Anim.InOut);
        for (int s = 1; s <= 7; s++) { count.Text = $"{s}"; await Task.Delay(170, c); }
        _front.Children.Clear();
        Burst(cap.X, cap.Y - 150, 14, 150);
        Set("RightShift", false);
        Wave(Sweep.FromPoint, cap.X, cap.Y);
        await Task.Delay(1000, c);
    }

    /// <summary>Num Lock is not on a 60% keyboard, so it floats in: its beeps shrink to silence.</summary>
    private async Task MutedBeep(CancellationToken c)
    {
        Dim();
        FloatingKey("Num Lock", W / 2, 420);
        for (int i = 0; i < 4; i++)
        {
            double size = 520 - i * 130;
            Circle(W / 2, 420, 60, size, 520, 1 - i * 0.22);
            await Task.Delay(260, c);
        }
        var slash = new Line { X1 = -130, Y1 = 62, X2 = 130, Y2 = -62, Stroke = Ui.Br("Accent"), StrokeThickness = 9, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeDashArray = [33, 33], StrokeDashOffset = 33 }.At(W / 2, 420);
        _front.Children.Add(slash);
        Anim.Go(slash, Shape.StrokeDashOffsetProperty, 0, 260, ease: Anim.InOut);
        await Task.Delay(300, c);
        Wave(Sweep.InFromEdges);
        await Task.Delay(850, c);
    }

    /// <summary>Alt + Shift: the language starts to turn, snaps back and gets locked.</summary>
    private async Task LanguageFlip(CancellationToken c)
    {
        Dim();
        Set("LeftAlt", true);
        await Task.Delay(110, c);
        Set("LeftShift", true);
        var flip = new ScaleTransform(1, 1);
        var text = new TextBlock { Text = L.S("EN", "PT"), FontSize = 64, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var plate = Plate(230, 130, text);
        plate.RenderTransform = flip;
        plate.RenderTransformOrigin = new(0.5, 0.5);
        _front.Children.Add(plate.At(W / 2 - 115, 250));
        await Task.Delay(260, c);
        for (int i = 0; i < 2; i++)
        {
            Anim.Go(flip, ScaleTransform.ScaleYProperty, 0, 120, ease: Anim.In);
            await Task.Delay(120, c);
            text.Text = i == 0 ? L.S("PT", "EN") : L.S("EN", "PT");
            Anim.Go(flip, ScaleTransform.ScaleYProperty, i == 0 ? 0.45 : 1, i == 0 ? 90 : 300, ease: i == 0 ? Anim.Out : Anim.Back);
            await Task.Delay(i == 0 ? 90 : 240, c);
        }
        var padlock = Glyph("\uE72E", 52).At(W / 2 + 84, 214);
        _front.Children.Add(padlock);
        Anim.Pop(padlock, from: 0.2, ms: 320);
        Set("LeftAlt", false);
        Set("LeftShift", false);
        Wave(Sweep.OutFromCenter);
        await Task.Delay(1050, c);
    }

    /// <summary>High contrast starts to cover the keyboard and is pushed back out.</summary>
    private async Task ContrastSweep(CancellationToken c)
    {
        Dim();
        Set("LeftAlt", true);
        Set("LeftShift", true);
        FloatingKey("Print Screen", W - 330, 560);
        var cover = new ScaleTransform(0, 1);
        _front.Children.Add(new Rectangle { Width = W, Height = H - 60, RadiusX = 26, RadiusY = 26, Fill = Brushes.White, Opacity = 0.88, RenderTransform = cover }.At(0, 30));
        await Task.Delay(280, c);
        Anim.Go(cover, ScaleTransform.ScaleXProperty, 0.46, 420, ease: Anim.InOut);
        await Task.Delay(520, c);
        Anim.Go(cover, ScaleTransform.ScaleXProperty, 0, 260, ease: Anim.In);
        await Task.Delay(200, c);
        Set("LeftAlt", false);
        Set("LeftShift", false);
        Wave(Sweep.Left);
        await Task.Delay(1150, c);
    }

    /// <summary>The screen reader begins to speak; its voice goes flat and the bubble closes.</summary>
    private async Task SilentVoice(CancellationToken c)
    {
        Dim();
        foreach (var k in new[] { "LWin", "LeftCtrl", "Return" }) { Set(k, true); await Task.Delay(90, c); }
        var bars = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var voices = new List<ScaleTransform>();
        for (int i = 0; i < 9; i++)
        {
            var s = new ScaleTransform(1, 0.12);
            voices.Add(s);
            bars.Children.Add(new Rectangle { Width = 12, Height = 84, RadiusX = 6, RadiusY = 6, Margin = new(5, 0, 5, 0), Fill = Ui.Br("Accent"), RenderTransform = s, RenderTransformOrigin = new(0.5, 0.5) });
        }
        var bubble = Plate(290, 140, bars).At(W / 2 - 145, 240);
        _front.Children.Add(bubble);
        Anim.Pop(bubble, from: 0.4, ms: 300);
        await Task.Delay(240, c);
        for (int beat = 0; beat < 7; beat++)
        {
            double loud = 1 - beat / 7.0;
            for (int i = 0; i < voices.Count; i++)
                Anim.Go(voices[i], ScaleTransform.ScaleYProperty, 0.12 + loud * Math.Abs(Math.Sin(i * 1.7 + beat * 2.1)) * 0.88, 110);
            await Task.Delay(115, c);
        }
        foreach (var v in voices) Anim.Go(v, ScaleTransform.ScaleYProperty, 0.06, 120);
        foreach (var k in new[] { "LWin", "LeftCtrl", "Return" }) Set(k, false);
        await Task.Delay(220, c);
        Anim.Go(bubble, OpacityProperty, 0, 220);
        Wave(Sweep.Down);
        await Task.Delay(1000, c);
    }

    // ---------- props ----------

    /// <summary>A Windows prompt tries to open; the ring closes around it and it is gone.</summary>
    private async Task Prompt(string title, double x, double y, CancellationToken c)
    {
        static Border Fake(string t) => new()
        {
            Width = 120, Height = 40, CornerRadius = new(6), Margin = new(0, 0, 12, 0), Background = Brushes.White, BorderBrush = Brushes.LightGray, BorderThickness = new(1),
            Child = new TextBlock { Text = t, FontSize = 18, Foreground = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        };
        var scale = new ScaleTransform(0.5, 0.5);
        var window = new Border
        {
            Width = 400, Height = 150, CornerRadius = new(14), Background = new SolidColorBrush(Color.FromRgb(243, 243, 243)), RenderTransform = scale, RenderTransformOrigin = new(0.5, 0.5), Opacity = 0,
            Child = new StackPanel
            {
                Margin = new(24, 20, 24, 0),
                Children =
                {
                    new TextBlock { Text = title, FontSize = 27, FontWeight = FontWeights.SemiBold, Foreground = Brushes.Black },
                    new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 24, 0, 0), Children = { Fake(L.S("Yes", "Sim")), Fake(L.S("No", "Não")) } }
                }
            }
        };
        _front.Children.Add(window.At(x - 200, y - 75));
        Anim.Go(window, OpacityProperty, 1, 110);
        Zoom(scale, 1, 260, Anim.Back);
        await Task.Delay(560, c);
        var ring = Arc(x, y, 210, 14);
        Anim.Go(ring, Shape.StrokeDashOffsetProperty, 0, 380, ease: Anim.InOut);
        await Task.Delay(370, c);
        Zoom(scale, 0.1, 220, Anim.In);
        Anim.Go(window, OpacityProperty, 0, 180, 60);
        await Task.Delay(300, c);
        Anim.Go(ring, OpacityProperty, 0, 380, 200);
        await Task.Delay(600, c);
    }

    private static void Zoom(ScaleTransform s, double to, double ms, System.Windows.Media.Animation.IEasingFunction ease)
    {
        Anim.Go(s, ScaleTransform.ScaleXProperty, to, ms, ease: ease);
        Anim.Go(s, ScaleTransform.ScaleYProperty, to, ms, ease: ease);
    }

    /// <summary>A ring that starts empty; animate StrokeDashOffset to 0 to close it.</summary>
    private Ellipse Arc(double x, double y, double size, double thick)
    {
        double turn = Math.PI * (size - thick) / thick;
        var ring = new Ellipse
        {
            Width = size, Height = size, Stroke = Ui.Br("Accent"), StrokeThickness = thick, StrokeDashArray = [turn, turn], StrokeDashOffset = turn,
            RenderTransformOrigin = new(0.5, 0.5), RenderTransform = new RotateTransform(-90)
        }.At(x - size / 2, y - size / 2);
        _front.Children.Add(ring);
        return ring;
    }

    /// <summary>A circle that grows and fades.</summary>
    private void Circle(double x, double y, double from, double to, double ms, double strength = 1)
    {
        var s = new ScaleTransform(from / to, from / to);
        var ring = new Ellipse { Width = to, Height = to, Stroke = Ui.Br("Accent"), StrokeThickness = 6, RenderTransform = s, RenderTransformOrigin = new(0.5, 0.5), Opacity = strength }.At(x - to / 2, y - to / 2);
        _front.Children.Add(ring);
        Zoom(s, 1, ms, Anim.Out);
        Anim.Go(ring, OpacityProperty, 0, ms);
    }

    private void Burst(double x, double y, int count, double reach)
    {
        for (int i = 0; i < count; i++)
        {
            double a = 2 * Math.PI * i / count;
            var move = new TranslateTransform(Math.Cos(a) * 44, Math.Sin(a) * 44);
            var bit = new Ellipse { Width = 16, Height = 16, Fill = Ui.Br("Accent"), RenderTransform = move }.At(x - 8, y - 8);
            _front.Children.Add(bit);
            Anim.Go(move, TranslateTransform.XProperty, Math.Cos(a) * reach, 520);
            Anim.Go(move, TranslateTransform.YProperty, Math.Sin(a) * reach, 520);
            Anim.Go(bit, OpacityProperty, 0, 420, 100);
        }
    }

    private void FloatingKey(string name, double x, double y)
    {
        var press = new ScaleTransform(1, 1);
        var key = new Border
        {
            Width = 210, Height = 92, CornerRadius = new(14), Background = Ui.Br("Raised"), BorderBrush = Ui.Br("Accent"), BorderThickness = new(3), RenderTransform = press, RenderTransformOrigin = new(0.5, 0.5),
            Child = new TextBlock { Text = name, FontSize = 27, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        };
        _front.Children.Add(key.At(x - 105, y - 46));
        Anim.Go(press, ScaleTransform.ScaleXProperty, 0.92, 90, 160);
        Anim.Go(press, ScaleTransform.ScaleYProperty, 0.92, 90, 160);
    }

    private static Border Plate(double w, double h, UIElement child) => new()
    {
        Width = w, Height = h, CornerRadius = new(22), Background = Ui.Br("Bg"), BorderBrush = Ui.Br("Accent"), BorderThickness = new(3), Child = child
    };

    private static TextBlock Glyph(string glyph, double size) => new() { Text = glyph, FontFamily = Icons, FontSize = size, Foreground = Ui.Br("Accent") };
}
