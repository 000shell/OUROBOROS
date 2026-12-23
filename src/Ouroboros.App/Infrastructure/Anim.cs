using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Ouroboros.App.Infrastructure;

/// <summary>
/// Small animation helpers. Curves and motions follow the CSS presets of animista.net (slide-in-bottom, scale-in-center,
/// scale-in-ver-top). The user can turn motion off in Settings. Every animation ends, so an idle window draws nothing.
/// </summary>
public static class Anim
{
    /// <summary>Off in --capture mode so screenshots never catch a half-finished animation.</summary>
    public static bool Enabled => AppState.Settings.Animations && !Capture;
    private static readonly bool Capture = Environment.GetCommandLineArgs().Contains("--capture");

    /// <summary>animista's default ease-out: cubic-bezier(0.250, 0.460, 0.450, 0.940).</summary>
    public static readonly IEasingFunction Out = new Bezier(0.25, 0.46, 0.45, 0.94);
    /// <summary>cubic-bezier(0.455, 0.030, 0.515, 0.955): animista's ease-in-out.</summary>
    public static readonly IEasingFunction InOut = new Bezier(0.455, 0.03, 0.515, 0.955);
    /// <summary>cubic-bezier(0.550, 0.085, 0.680, 0.530): animista's ease-in (exits).</summary>
    public static readonly IEasingFunction In = new Bezier(0.55, 0.085, 0.68, 0.53);
    /// <summary>cubic-bezier(0.175, 0.885, 0.320, 1.275): a soft overshoot for pops.</summary>
    public static readonly IEasingFunction Back = new Bezier(0.175, 0.885, 0.32, 1.275);

    public static DoubleAnimation To(double to, double ms, double delayMs = 0, IEasingFunction? ease = null, double? from = null) =>
        new(to, TimeSpan.FromMilliseconds(ms))
        {
            From = from, BeginTime = TimeSpan.FromMilliseconds(delayMs), EasingFunction = ease ?? Out, FillBehavior = FillBehavior.HoldEnd
        };

    /// <summary>Animates to a value, or sets it at once when motion is off.</summary>
    public static void Go(IAnimatable o, DependencyProperty p, double to, double ms, double delayMs = 0, IEasingFunction? ease = null)
    {
        if (Enabled) { o.BeginAnimation(p, To(to, ms, delayMs, ease)); return; }
        o.BeginAnimation(p, null);
        ((DependencyObject)o).SetValue(p, to);
    }

    /// <summary>Goes to a peak and settles on the end value.</summary>
    public static void Pulse(IAnimatable o, DependencyProperty p, double peak, double end, double upMs, double downMs, double delayMs = 0)
    {
        if (!Enabled) { Go(o, p, end, 0); return; }
        var a = new DoubleAnimationUsingKeyFrames { BeginTime = TimeSpan.FromMilliseconds(delayMs) };
        a.KeyFrames.Add(new EasingDoubleKeyFrame(peak, TimeSpan.FromMilliseconds(upMs), Out));
        a.KeyFrames.Add(new EasingDoubleKeyFrame(end, TimeSpan.FromMilliseconds(upMs + downMs), Out));
        o.BeginAnimation(p, a);
    }

    /// <summary>Plays a list of values with the same time between them, then releases the property.</summary>
    public static void Play(IAnimatable o, DependencyProperty p, double stepMs, double delayMs, params double[] values)
    {
        if (!Enabled) return;
        var a = new DoubleAnimationUsingKeyFrames { BeginTime = TimeSpan.FromMilliseconds(delayMs), FillBehavior = FillBehavior.Stop };
        for (int i = 0; i < values.Length; i++) a.KeyFrames.Add(new EasingDoubleKeyFrame(values[i], TimeSpan.FromMilliseconds(stepMs * (i + 1)), InOut));
        o.BeginAnimation(p, a);
    }

    public enum Entrance { Rise, Sides, Pop, Unfold, Fall }

    /// <summary>A card arriving on the page. Hidden from the first frame, also while it waits its turn, so nothing flickers.</summary>
    public static void Appear(FrameworkElement e, Entrance how, double delayMs, bool left)
    {
        if (!Enabled) return;
        var scale = new ScaleTransform();
        var move = new TranslateTransform();
        e.RenderTransformOrigin = new Point(how == Entrance.Unfold ? 0 : 0.5, how == Entrance.Unfold ? 0 : 0.5);
        e.RenderTransform = new TransformGroup { Children = { scale, move } };
        DoubleAnimationUsingKeyFrames Keys(double from, double to, double ms, IEasingFunction ease) => new()
        {
            KeyFrames =
            {
                new DiscreteDoubleKeyFrame(from, TimeSpan.Zero), new DiscreteDoubleKeyFrame(from, TimeSpan.FromMilliseconds(delayMs)),
                new EasingDoubleKeyFrame(to, TimeSpan.FromMilliseconds(delayMs + ms), ease)
            }
        };
        e.BeginAnimation(UIElement.OpacityProperty, null);
        e.Opacity = 0;
        e.BeginAnimation(UIElement.OpacityProperty, Keys(0, 1, 190, Out));
        switch (how)
        {
            case Entrance.Rise: move.BeginAnimation(TranslateTransform.YProperty, Keys(26, 0, 300, Out)); break;
            case Entrance.Fall: move.BeginAnimation(TranslateTransform.YProperty, Keys(-22, 0, 340, Back)); break;
            case Entrance.Sides: move.BeginAnimation(TranslateTransform.XProperty, Keys(left ? -46 : 46, 0, 320, Out)); break;
            case Entrance.Pop:
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, Keys(0.86, 1, 340, Back));
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, Keys(0.86, 1, 340, Back));
                break;
            case Entrance.Unfold: scale.BeginAnimation(ScaleTransform.ScaleYProperty, Keys(0.55, 1, 300, Out)); break;
        }
    }

    /// <summary>slide-in-bottom: fades in while it slides into place. Leaves no animation clock behind once done.</summary>
    public static void Enter(UIElement e, double delayMs = 0, double dx = 0, double dy = 18, double ms = 450)
    {
        if (!Enabled) return;
        var shift = new TranslateTransform(dx, dy);
        e.RenderTransform = shift;
        e.Opacity = 0;
        var fade = To(1, ms * 0.8, delayMs, from: 0);
        fade.Completed += (_, _) => { e.BeginAnimation(UIElement.OpacityProperty, null); e.Opacity = 1; };
        e.BeginAnimation(UIElement.OpacityProperty, fade);
        shift.BeginAnimation(TranslateTransform.XProperty, To(0, ms, delayMs));
        shift.BeginAnimation(TranslateTransform.YProperty, To(0, ms, delayMs));
    }

    /// <summary>Staggered entrance for the first children of a panel (page sections, cards).</summary>
    public static void Stagger(Panel panel, int max = 10, double stepMs = 50)
    {
        int i = 0;
        foreach (UIElement child in panel.Children)
        {
            if (i >= max) break;
            Enter(child, i++ * stepMs);
        }
    }

    /// <summary>scale-in-center with a soft overshoot.</summary>
    public static void Pop(UIElement e, double delayMs = 0, double from = 0.8, double ms = 450)
    {
        if (!Enabled) return;
        var s = new ScaleTransform(from, from);
        e.RenderTransformOrigin = new Point(0.5, 0.5);
        e.RenderTransform = s;
        e.Opacity = 0;
        e.BeginAnimation(UIElement.OpacityProperty, To(1, ms * 0.6, delayMs, from: 0));
        s.BeginAnimation(ScaleTransform.ScaleXProperty, To(1, ms, delayMs, Back));
        s.BeginAnimation(ScaleTransform.ScaleYProperty, To(1, ms, delayMs, Back));
    }

    /// <summary>scale-in-ver-top: unfolds downward from its top edge (expanding details).</summary>
    public static void Unfold(UIElement e, double ms = 320)
    {
        if (!Enabled) return;
        var s = new ScaleTransform(1, 0.6);
        e.RenderTransformOrigin = new Point(0.5, 0);
        e.RenderTransform = s;
        e.BeginAnimation(UIElement.OpacityProperty, To(1, ms * 0.8, from: 0));
        s.BeginAnimation(ScaleTransform.ScaleYProperty, To(1, ms));
    }

    /// <summary>Card hover: lifts by a few pixels (animista shadow-drop-center feel without a costly shadow).</summary>
    public static void Lift(FrameworkElement e, double by = 3)
    {
        var t = new TranslateTransform();
        e.RenderTransform = t;
        e.MouseEnter += (_, _) => { if (Enabled) t.BeginAnimation(TranslateTransform.YProperty, To(-by, 220)); };
        e.MouseLeave += (_, _) => { if (Enabled) t.BeginAnimation(TranslateTransform.YProperty, To(0, 260)); };
    }

    /// <summary>Counts a number up to its value (hero figures).</summary>
    public static void CountUp(TextBlock t, double value, Func<double, string> format, double ms = 900, double from = 0)
    {
        t.Text = format(value);
        if (!Enabled || from == value) return;
        var t0 = DateTime.Now;
        EventHandler? tick = null;
        tick = (_, _) =>
        {
            var k = Math.Min(1, (DateTime.Now - t0).TotalMilliseconds / ms);
            t.Text = format(from + (value - from) * Out.Ease(k));
            if (k >= 1) CompositionTarget.Rendering -= tick;
        };
        t.Loaded += (_, _) => CompositionTarget.Rendering += tick;
        t.Unloaded += (_, _) => CompositionTarget.Rendering -= tick;
    }

    /// <summary>Every button sinks slightly while pressed and springs back (animista "scale-down" + back ease).</summary>
    public static void RegisterButtonPress()
    {
        void Press(object s, double to, IEasingFunction ease, double ms)
        {
            if (!Enabled || s is not Button b || !b.IsEnabled) return;
            if (b.RenderTransform is not ScaleTransform st)
            {
                if (b.RenderTransform is not null && b.RenderTransform != Transform.Identity) return;
                st = new ScaleTransform();
                b.RenderTransform = st;
                b.RenderTransformOrigin = new Point(0.5, 0.5);
            }
            st.BeginAnimation(ScaleTransform.ScaleXProperty, To(to, ms, ease: ease));
            st.BeginAnimation(ScaleTransform.ScaleYProperty, To(to, ms, ease: ease));
        }
        EventManager.RegisterClassHandler(typeof(Button), UIElement.PreviewMouseLeftButtonDownEvent,
            new System.Windows.Input.MouseButtonEventHandler((s, _) => Press(s, 0.95, Out, 90)), true);
        EventManager.RegisterClassHandler(typeof(Button), UIElement.PreviewMouseLeftButtonUpEvent,
            new System.Windows.Input.MouseButtonEventHandler((s, _) => Press(s, 1, Back, 280)), true);
        EventManager.RegisterClassHandler(typeof(Button), UIElement.MouseLeaveEvent,
            new System.Windows.Input.MouseEventHandler((s, _) => Press(s, 1, Back, 280)), true);
    }

    public static Task Run(this DoubleAnimation a, IAnimatable target, DependencyProperty p)
    {
        var tcs = new TaskCompletionSource();
        a.Completed += (_, _) => tcs.TrySetResult();
        target.BeginAnimation(p, a);
        return tcs.Task;
    }

    /// <summary>CSS cubic-bezier(x1, y1, x2, y2) as a WPF easing function.</summary>
    private sealed class Bezier(double x1, double y1, double x2, double y2) : IEasingFunction
    {
        public double Ease(double t)
        {
            if (t <= 0) return 0;
            if (t >= 1) return 1;
            // Solve x(u) = t for u with Newton steps, then return y(u).
            double u = t;
            for (int i = 0; i < 8; i++)
            {
                double x = B(u, x1, x2) - t, d = D(u, x1, x2);
                if (Math.Abs(x) < 1e-6 || d == 0) break;
                u = Math.Clamp(u - x / d, 0, 1);
            }
            return B(u, y1, y2);
        }

        private static double B(double u, double a, double b) => 3 * a * u * (1 - u) * (1 - u) + 3 * b * u * u * (1 - u) + u * u * u;
        private static double D(double u, double a, double b) => 3 * a * (1 - u) * (1 - u) + 6 * (b - a) * u * (1 - u) + 3 * (1 - b) * u * u;
    }
}
