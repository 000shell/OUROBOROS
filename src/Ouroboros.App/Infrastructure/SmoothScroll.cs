using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Ouroboros.App.Infrastructure;

/// <summary>
/// Smooth mouse-wheel scrolling for every ScrollViewer in the app (registered once at startup). Each wheel step moves a
/// target, and every frame covers a fixed share of what is left: it starts at once, never waits and never restarts.
/// </summary>
public static class SmoothScroll
{
    /// <summary>Pixels per wheel notch, and the time in which about two thirds of the distance is covered.</summary>
    private const double Step = 170, TimeConstant = 0.055;

    private sealed class Glide(ScrollViewer view)
    {
        public double Position = view.VerticalOffset, Target = view.VerticalOffset;
        private TimeSpan? _last;

        public void Frame(object? sender, EventArgs e)
        {
            var now = ((RenderingEventArgs)e).RenderingTime;
            if (now == _last) return;   // WPF can raise the event twice for one frame
            var dt = _last is { } last ? Math.Min(0.05, (now - last).TotalSeconds) : 1 / 60.0;
            _last = now;
            Target = Math.Clamp(Target, 0, view.ScrollableHeight);
            Position += (Target - Position) * (1 - Math.Exp(-dt / TimeConstant));
            if (Math.Abs(Target - Position) < 0.5) { Position = Target; Stop(view); }
            view.ScrollToVerticalOffset(Position);
        }
    }

    private static readonly Dictionary<ScrollViewer, Glide> Moving = [];

    public static void Register()
    {
        EventManager.RegisterClassHandler(typeof(ScrollViewer), UIElement.PreviewMouseWheelEvent, new MouseWheelEventHandler(OnWheel));
        // Taking hold of the scroll bar or pressing a key wins over a glide that is still running.
        EventManager.RegisterClassHandler(typeof(ScrollViewer), UIElement.PreviewMouseDownEvent, new MouseButtonEventHandler((s, _) => Stop((ScrollViewer)s)));
        EventManager.RegisterClassHandler(typeof(ScrollViewer), UIElement.PreviewKeyDownEvent, new KeyEventHandler((s, _) => Stop((ScrollViewer)s)));
    }

    public static void Stop(ScrollViewer view)
    {
        if (Moving.Remove(view, out var g)) CompositionTarget.Rendering -= g.Frame;
    }

    private static void OnWheel(object sender, MouseWheelEventArgs e)
    {
        var sv = (ScrollViewer)sender;
        if (e.Handled || !Anim.Enabled || sv.ScrollableHeight <= 0) return;
        // Item-based scrolling (virtualizing lists without pixel units) keeps the default behavior.
        if (sv.CanContentScroll && VirtualizingPanel.GetScrollUnit(sv.TemplatedParent as DependencyObject ?? sv) != ScrollUnit.Pixel) return;
        // Preview events reach the outer viewer first: leave the wheel to an inner viewer under the mouse that can scroll.
        if (Inner(e.OriginalSource as DependencyObject, sv)) return;

        if (!Moving.TryGetValue(sv, out var g))
        {
            Moving[sv] = g = new Glide(sv);
            CompositionTarget.Rendering += g.Frame;
        }
        g.Target = Math.Clamp(g.Target - e.Delta / 120.0 * Step, 0, sv.ScrollableHeight);
        e.Handled = true;
    }

    private static bool Inner(DependencyObject? d, ScrollViewer outer)
    {
        for (; d is not null && d != outer; d = d is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d))
            if (d is ScrollViewer { ScrollableHeight: > 0 }) return true;
        return false;
    }
}
