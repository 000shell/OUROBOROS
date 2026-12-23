using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Ouroboros.App.Infrastructure;

namespace Ouroboros.App.Stages;

/// <summary>The drawn mouse does what the real one does: clicks, wheel and side buttons. Applying a tweak plays a light on it.</summary>
public sealed class MouseStage : Canvas
{
    private sealed record Part(UIElement? Piece, Transform? Move, Image Light);

    private readonly Dictionary<MouseButton, Part> _parts = [];
    private readonly HashSet<MouseButton> _down = [];
    private readonly TranslateTransform _roll = new();
    private double _turned;

    public IReadOnlySet<MouseButton> Down => _down;
    public double Turned => _turned;
    public double LightOf(MouseButton b) => _parts[b].Light.Opacity;

    public MouseStage()
    {
        Width = 754;
        Height = 1300;
        IsHitTestVisible = false;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
        var layout = StageArt.Layout("mouse.json");
        double[] Box(string name) => [.. layout.GetProperty(name).EnumerateArray().Select(v => v.GetDouble())];
        Image Light(string name)
        {
            var r = Box(name + "_glow");
            return new Image { Source = StageArt.Light($"mouse_{name}_glow.png"), Width = r[2], Height = r[3], Opacity = 0 }.At(r[0], r[1]);
        }
        Children.Add(new Image { Source = StageArt.Picture("mouse_base.png"), Width = Width, Height = Height });
        foreach (var (name, button) in new[] { ("left", MouseButton.Left), ("right", MouseButton.Right), ("front", MouseButton.XButton2), ("rear", MouseButton.XButton1) })
        {
            var r = Box(name);
            Transform move = name is "front" or "rear" ? new TranslateTransform() : new ScaleTransform(1, 1, r[2] / 2, r[3]);
            var piece = new Image { Source = StageArt.Picture($"mouse_{name}.png"), Width = r[2], Height = r[3], RenderTransform = move }.At(r[0], r[1]);
            var light = Light(name);
            Children.Add(piece);
            Children.Add(light);
            _parts[button] = new(piece, move, light);
        }
        // Grooves that run when the wheel turns, faded at both ends because the wheel curves away.
        var groove = new DrawingBrush(new GeometryDrawing(new SolidColorBrush(Color.FromArgb(215, 0, 0, 0)), null, new RectangleGeometry(new(0, 0, 36, 5))))
        {
            TileMode = TileMode.Tile, Stretch = Stretch.None, Viewport = new(0, 0, 36, 13), ViewportUnits = BrushMappingMode.Absolute,
            Viewbox = new(0, 0, 36, 13), ViewboxUnits = BrushMappingMode.Absolute, Transform = _roll
        };
        static GradientStop Stop(byte alpha, double at) => new(Color.FromArgb(alpha, 0, 0, 0), at);
        var fade = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(0, 1), GradientStops = { Stop(0, 0.04), Stop(230, 0.3), Stop(230, 0.7), Stop(0, 0.96) } };
        Children.Add(new Border { Width = 36, Height = 150, CornerRadius = new(4), Background = groove, OpacityMask = fade }.At(359, 275));
        var wheel = Light("wheel");
        Children.Add(wheel);
        _parts[MouseButton.Middle] = new(null, null, wheel);
    }

    public void Press(MouseButton b, bool down)
    {
        if (down ? !_down.Add(b) : !_down.Remove(b)) return;
        var (piece, move, light) = _parts[b];
        double ms = down ? 45 : 200;
        Anim.Go(light, OpacityProperty, down ? 1 : 0, down ? 40 : 420);
        if (piece is null) return;
        Anim.Go(piece, OpacityProperty, down ? 0.68 : 1, ms);
        if (move is ScaleTransform s)
        {
            Anim.Go(s, ScaleTransform.ScaleXProperty, down ? 0.985 : 1, ms);
            Anim.Go(s, ScaleTransform.ScaleYProperty, down ? 0.975 : 1, ms);
        }
        else Anim.Go(move!, TranslateTransform.XProperty, down ? 6 : 0, ms);
    }

    public void ReleaseAll() { foreach (var b in _down.ToArray()) Press(b, false); }

    public void Wheel(int delta)
    {
        _turned += delta / 120.0 * 39;
        Anim.Go(_roll, TranslateTransform.YProperty, _turned, 260);
        Flash(MouseButton.Middle, 0, 480);
    }

    private void Flash(MouseButton b, double delay, double fade = 520) =>
        Anim.Pulse(_parts[b].Light, OpacityProperty, 1, _down.Contains(b) ? 1 : 0, 70, fade, delay);

    /// <summary>Only light, never movement: each tweak has its own order.</summary>
    public void Play(string tweakId, bool applied)
    {
        const MouseButton L = MouseButton.Left, R = MouseButton.Right, M = MouseButton.Middle, F = MouseButton.XButton2, B = MouseButton.XButton1;
        (MouseButton Button, int At)[] steps = !applied ? [(M, 0), (R, 90), (L, 90), (F, 180), (B, 180)] : tweakId switch
        {
            "input.mouse.precision-off" => [(L, 0), (R, 170), (L, 340), (R, 510), (L, 680), (R, 680)],   // even beats: constant speed
            "input.mouse.speed-1to1" => [(L, 0), (R, 0), (L, 420), (R, 420)],                            // both sides equal
            "input.mouse.hover-fast" => [(B, 0), (F, 70), (L, 140), (M, 200), (R, 260)],                 // one quick sweep
            "input.mousekeys.shortcut-off" => [(F, 0), (B, 0), (M, 220), (F, 440), (B, 440)],            // side lock
            _ => [(L, 0), (M, 90), (R, 180), (F, 270), (B, 360)]
        };
        foreach (var g in steps.GroupBy(s => s.Button)) Chain(g.Key, [.. g.Select(s => s.At)]);
    }

    private async void Chain(MouseButton b, int[] at)
    {
        var last = 0;
        foreach (var t in at)
        {
            if (t > last) await Task.Delay(t - last);
            last = t;
            Flash(b, 0, 360);
        }
    }
}
