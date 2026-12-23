using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Ouroboros.App.Infrastructure;

/// <summary>
/// The icon of a tweak card inside its ring. Applying closes the ring and plays a motion that fits what the tweak does
/// (a clock turns, energy flashes, an eye blinks, an ad bursts); undoing opens the ring again.
/// </summary>
public sealed class CardIcon : Grid
{
    public enum Motion { Spin, Zap, Blink, Slash, Drop, Flip, Waves, Burst, Shrink, Swing, Slide, Jump }

    private const double Size = 42, Thick = 2.5, Turn = Math.PI * (Size - Thick) / Thick;

    private readonly TextBlock _icon;
    private readonly ScaleTransform _scale = new();
    private readonly RotateTransform _angle = new();
    private readonly TranslateTransform _move = new();
    private readonly Ellipse _ring, _head;
    private readonly RotateTransform _orbit = new();
    private readonly Canvas _effects = new() { IsHitTestVisible = false };
    private readonly Motion _motion;

    public CardIcon(string glyph, Motion motion)
    {
        _motion = motion;
        Width = Height = Size;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Top;
        _icon = new TextBlock
        {
            Text = ((char)Convert.ToInt32(glyph, 16)).ToString(), FontFamily = Ui.IconFont, FontSize = 17, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            RenderTransformOrigin = new(0.5, 0.5), RenderTransform = new TransformGroup { Children = { _scale, _angle, _move } }
        };
        _ring = new Ellipse
        {
            Stroke = Ui.Br("Accent"), StrokeThickness = Thick, StrokeDashArray = [Turn, Turn], StrokeDashOffset = Turn, RenderTransformOrigin = new(0.5, 0.5), RenderTransform = new RotateTransform(-90)
        };
        _head = new Ellipse { Width = 7, Height = 7, Fill = Ui.Br("Accent"), Opacity = 0, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new(0, -3, 0, 0) };
        Children.Add(new Ellipse { Stroke = Ui.Br("Line"), StrokeThickness = Thick });
        Children.Add(_ring);
        Children.Add(new Grid { RenderTransformOrigin = new(0.5, 0.5), RenderTransform = _orbit, Children = { _head } });
        Children.Add(_effects);
        // The icon can leave its place and come back, but never outside the ring.
        Children.Add(new Border { Clip = new EllipseGeometry(new(Size / 2, Size / 2), Size / 2 - Thick, Size / 2 - Thick), Child = _icon });
    }

    public void Set(bool on, bool animate)
    {
        _icon.Foreground = Ui.Br(on ? "Accent" : "Muted");
        double ms = !animate ? 0 : on ? 560 : 320;
        Anim.Go(_ring, Shape.StrokeDashOffsetProperty, on ? 0 : Turn, ms, ease: Anim.InOut);
        if (!animate || !Anim.Enabled) return;
        _effects.Children.Clear();
        if (!on) { Anim.Play(_angle, RotateTransform.AngleProperty, 110, 0, -50, 12, 0); return; }
        Anim.Play(_orbit, RotateTransform.AngleProperty, ms, 0, 360);
        Anim.Pulse(_head, OpacityProperty, 1, 0, 60, 640);
        Perform();
    }

    /// <summary>A small nod when the pointer enters the card.</summary>
    public void Nod() { Both(130, 0, 1.12, 1); }

    private void Both(double step, double delay, params double[] values)
    {
        Anim.Play(_scale, ScaleTransform.ScaleXProperty, step, delay, values);
        Anim.Play(_scale, ScaleTransform.ScaleYProperty, step, delay, values);
    }

    private void Perform()
    {
        switch (_motion)
        {
            case Motion.Spin: Anim.Play(_angle, RotateTransform.AngleProperty, 330, 0, 200, 375, 360); break;
            case Motion.Zap:
                Anim.Play(_move, TranslateTransform.XProperty, 38, 0, -5, 5, -4, 4, -3, 3, 0);
                Anim.Play(_icon, OpacityProperty, 55, 0, 0.2, 1, 0.3, 1);
                Both(140, 260, 1.4, 1);
                break;
            case Motion.Blink: Anim.Play(_scale, ScaleTransform.ScaleYProperty, 95, 60, 0.06, 1, 1, 0.06, 1); break;
            case Motion.Slash:
                var line = new Line
                {
                    X1 = 12, Y1 = 42, X2 = 42, Y2 = 12, Stroke = Ui.Br("Accent"), StrokeThickness = 3, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeDashArray = [15, 15], StrokeDashOffset = 15
                };
                _effects.Children.Add(line);
                Anim.Go(line, Shape.StrokeDashOffsetProperty, 0, 240, 120, Anim.InOut);
                Anim.Go(line, OpacityProperty, 0, 380, 760);
                Anim.Play(_icon, OpacityProperty, 200, 160, 0.35, 0.35, 1);
                break;
            case Motion.Drop: Anim.Play(_move, TranslateTransform.YProperty, 160, 0, 44, 44, 0, -5, 0); Anim.Play(_icon, OpacityProperty, 160, 0, 0, 0, 1); break;
            case Motion.Flip: Anim.Play(_scale, ScaleTransform.ScaleXProperty, 130, 0, 0, -1, 0, 1); break;
            case Motion.Waves:
                for (int i = 0; i < 3; i++)
                {
                    var s = new ScaleTransform(0.3, 0.3);
                    var wave = new Ellipse { Width = Size, Height = Size, Stroke = Ui.Br("Accent"), StrokeThickness = 2.5, RenderTransform = s, RenderTransformOrigin = new(0.5, 0.5), Opacity = 0 };
                    _effects.Children.Add(wave);
                    Anim.Pulse(wave, OpacityProperty, 0.9, 0, 60, 480, i * 150);
                    Anim.Go(s, ScaleTransform.ScaleXProperty, 1.5, 540, i * 150);
                    Anim.Go(s, ScaleTransform.ScaleYProperty, 1.5, 540, i * 150);
                }
                break;
            case Motion.Burst:
                Both(120, 0, 0.5, 1.35, 1);
                for (int i = 0; i < 8; i++)
                {
                    double a = Math.PI * i / 4;
                    var move = new TranslateTransform();
                    var bit = new Ellipse { Width = 5, Height = 5, Fill = Ui.Br("Accent"), Opacity = 0, RenderTransform = move };
                    Canvas.SetLeft(bit, Size / 2 - 2.5);
                    Canvas.SetTop(bit, Size / 2 - 2.5);
                    _effects.Children.Add(bit);
                    Anim.Pulse(bit, OpacityProperty, 1, 0, 40, 460, 120);
                    Anim.Go(move, TranslateTransform.XProperty, Math.Cos(a) * 42, 480, 120);
                    Anim.Go(move, TranslateTransform.YProperty, Math.Sin(a) * 42, 480, 120);
                }
                break;
            case Motion.Shrink: Both(190, 0, 0.08, 0.08, 1.2, 1); break;
            case Motion.Swing: Anim.Play(_angle, RotateTransform.AngleProperty, 105, 0, 26, -22, 16, -10, 5, 0); break;
            case Motion.Slide:
                Anim.Play(_move, TranslateTransform.XProperty, 170, 0, 44, 44, 0);
                Anim.Play(_icon, OpacityProperty, 170, 0, 0, 0, 1);
                break;
            case Motion.Jump: Anim.Play(_move, TranslateTransform.YProperty, 110, 0, -13, 0, -7, 0); Anim.Play(_scale, ScaleTransform.ScaleYProperty, 110, 0, 1.15, 0.82, 1.08, 1); break;
        }
    }

    private static readonly (string Word, Motion Motion)[] Rules =
    [
        ("turbo", Motion.Zap), ("fast-repeat", Motion.Jump), ("stickykeys", Motion.Slash), ("filterkeys", Motion.Drop), ("togglekeys", Motion.Waves), ("language-hotkey", Motion.Flip), ("highcontrast", Motion.Blink), ("narrator", Motion.Waves),
        ("precision", Motion.Slide), ("speed-1to1", Motion.Swing), ("hover", Motion.Jump), ("mousekeys", Motion.Slash),
        ("boot.dynamic", Motion.Spin), ("boot.platform", Motion.Zap), ("tsc", Motion.Spin), ("latency", Motion.Spin), ("last-access", Motion.Spin), ("menu-delay", Motion.Jump), ("restart-apps", Motion.Spin), ("vsync", Motion.Flip), ("settings-sync", Motion.Spin), ("driver-search", Motion.Slash),
        ("telemetry", Motion.Blink), ("diagtrack", Motion.Slash), ("typing-insights", Motion.Drop), ("typing", Motion.Slash), ("speech", Motion.Waves), ("ducking", Motion.Waves), ("location", Motion.Drop), ("activity", Motion.Spin), ("error-reporting", Motion.Swing), ("app-inventory", Motion.Slide), ("app-launch", Motion.Blink), ("language-list", Motion.Blink),
        ("web-search", Motion.Slide), ("cross-device", Motion.Swing), ("explorer-ads", Motion.Burst), ("autoplay", Motion.Slide), ("long-paths", Motion.Slide), ("short-names", Motion.Slide),
        ("advertising", Motion.Burst), ("suggestions", Motion.Burst), ("tailored", Motion.Burst), ("tips", Motion.Swing), ("consumer", Motion.Burst), ("recommended", Motion.Shrink), ("welcome", Motion.Drop),
        ("toasts", Motion.Swing), ("feedback", Motion.Swing), ("remote", Motion.Slash), ("maintenance", Motion.Swing), ("end-task", Motion.Shrink), ("recall", Motion.Blink), ("copilot", Motion.Shrink), ("widgets", Motion.Shrink), ("news", Motion.Drop),
        ("paint", Motion.Shrink), ("notepad", Motion.Slide), ("edge-ai", Motion.Spin), ("click-to-do", Motion.Blink), ("background-apps", Motion.Drop), ("fast-startup", Motion.Zap), ("startup", Motion.Jump),
        ("net.throttling", Motion.Waves), ("delivery", Motion.Drop), ("nic:", Motion.Waves), ("nicfix:", Motion.Swing), ("dns:", Motion.Spin), ("tcp:", Motion.Waves), ("clock:", Motion.Spin), ("radio:", Motion.Waves), ("display:", Motion.Flip), ("usbpm:", Motion.Zap),
        ("power-throttling", Motion.Zap), ("responsiveness", Motion.Jump), ("sysmain", Motion.Drop), ("indexer", Motion.Slide), ("aspm", Motion.Zap), ("selective-suspend", Motion.Zap), ("link-power", Motion.Jump), ("prefer-max", Motion.Zap),
        ("shader-cache", Motion.Drop), ("threaded", Motion.Jump), ("hags.on", Motion.Spin), ("hags.off", Motion.Flip), ("mpo", Motion.Blink), ("game-dvr", Motion.Slash), ("game-mode", Motion.Jump), ("fso", Motion.Shrink), ("games-high", Motion.Jump), ("controller", Motion.Zap),
        ("prefetch", Motion.Drop), ("paging", Motion.Shrink), ("disk-sleep", Motion.Spin), ("transparency", Motion.Blink), ("window-animation", Motion.Shrink), ("taskbar-animation", Motion.Jump), ("shadows", Motion.Slide), ("peek", Motion.Blink), ("wallpaper", Motion.Flip),
    ];

    public static Motion MotionFor(string id)
    {
        foreach (var (word, motion) in Rules) if (id.Contains(word, StringComparison.OrdinalIgnoreCase)) return motion;
        return (Motion)(id.Sum(ch => ch) % Enum.GetValues<Motion>().Length);
    }
}
