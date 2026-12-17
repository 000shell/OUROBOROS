using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Ouroboros.App.Infrastructure;

/// <summary>
/// Eased mouse-wheel scrolling for every ScrollViewer in the app (registered once at startup).
/// Wheel steps accumulate into a target offset, and the offset glides there.
/// </summary>
public static class SmoothScroll
{
    private static readonly DependencyProperty OffsetProperty = DependencyProperty.RegisterAttached("Offset", typeof(double), typeof(SmoothScroll),
        new PropertyMetadata(0.0, (d, e) => ((ScrollViewer)d).ScrollToVerticalOffset((double)e.NewValue)));
    private static readonly DependencyProperty TargetProperty = DependencyProperty.RegisterAttached("Target", typeof(double), typeof(SmoothScroll),
        new PropertyMetadata(double.NaN));

    public static void Register() =>
        EventManager.RegisterClassHandler(typeof(ScrollViewer), UIElement.PreviewMouseWheelEvent, new MouseWheelEventHandler(OnWheel));

    private static void OnWheel(object sender, MouseWheelEventArgs e)
    {
        var sv = (ScrollViewer)sender;
        if (e.Handled || !Anim.Enabled || sv.ScrollableHeight <= 0) return;
        // Item-based scrolling (virtualizing lists without pixel units) keeps the default behavior.
        if (sv.CanContentScroll && VirtualizingPanel.GetScrollUnit(sv.TemplatedParent as DependencyObject ?? sv) != ScrollUnit.Pixel) return;
        // Preview events reach the outer viewer first: leave the wheel to an inner viewer under the mouse that can scroll.
        if (Inner(e.OriginalSource as DependencyObject, sv) is { } inner && inner.ScrollableHeight > 0) return;

        double current = (double)sv.GetValue(TargetProperty);
        if (double.IsNaN(current) || Math.Abs(current - sv.VerticalOffset) > sv.ViewportHeight) current = sv.VerticalOffset;
        double target = Math.Clamp(current - e.Delta * 0.9, 0, sv.ScrollableHeight);
        sv.SetValue(TargetProperty, target);
        var a = Anim.To(target, 320, from: sv.VerticalOffset);
        a.Completed += (_, _) => { if ((double)sv.GetValue(TargetProperty) == target) sv.SetValue(TargetProperty, double.NaN); };
        sv.BeginAnimation(OffsetProperty, a);
        e.Handled = true;
    }

    private static ScrollViewer? Inner(DependencyObject? d, ScrollViewer outer)
    {
        ScrollViewer? found = null;
        while (d is not null && d != outer)
        {
            if (d is ScrollViewer s && s.ScrollableHeight > 0) found = s;
            d = d is System.Windows.Media.Visual or System.Windows.Media.Media3D.Visual3D ? System.Windows.Media.VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
        }
        return found;
    }
}
