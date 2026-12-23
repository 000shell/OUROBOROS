using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Ouroboros.App.Stages;

/// <summary>Pictures of the keyboard and the mouse, rendered once in Blender. The light is a mask that gets the accent color here.</summary>
internal static class StageArt
{
    private static Uri At(string file) => new("pack://application:,,,/OUROBOROS;component/Assets/stage/" + file);

    public static BitmapImage Picture(string file)
    {
        var b = new BitmapImage(At(file));
        b.Freeze();
        return b;
    }

    public static BitmapSource Light(string file)
    {
        var color = ((SolidColorBrush)Infrastructure.Ui.Br("Accent")).Color;
        var source = new FormatConvertedBitmap(Picture(file), PixelFormats.Bgra32, null, 0);
        int w = source.PixelWidth, h = source.PixelHeight;
        var px = new byte[w * h * 4];
        source.CopyPixels(px, w * 4, 0);
        for (int i = 0; i < px.Length; i += 4) (px[i], px[i + 1], px[i + 2]) = (color.B, color.G, color.R);
        var lit = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, px, w * 4);
        lit.Freeze();
        return lit;
    }

    public static JsonElement Layout(string file)
    {
        using var s = Application.GetResourceStream(At(file)).Stream;
        return JsonDocument.Parse(s).RootElement;
    }

    public static T At<T>(this T e, double x, double y) where T : UIElement
    {
        Canvas.SetLeft(e, x);
        Canvas.SetTop(e, y);
        return e;
    }
}
