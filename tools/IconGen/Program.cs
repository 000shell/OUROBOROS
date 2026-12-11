// Renders the OUROBOROS serpent icon to PNG sizes and a multi-size .ico. Run: dotnet run --project tools/IconGen -- <outDir>
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

static class Program
{
    static readonly Color Violet = Color.FromRgb(0x9D, 0x6B, 0xFF);
    static readonly Color DeepViolet = Color.FromRgb(0x6D, 0x3B, 0xE0);

    [STAThread]
    static void Main(string[] args)
    {
        var outDir = args.Length > 0 ? args[0] : ".";
        Directory.CreateDirectory(outDir);
        int[] sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256];
        var pngs = new List<byte[]>();
        foreach (var s in sizes)
        {
            var png = Render(s);
            pngs.Add(png);
            if (s is 256 or 64 or 32) File.WriteAllBytes(Path.Combine(outDir, $"ouroboros-{s}.png"), png);
        }
        File.WriteAllBytes(Path.Combine(outDir, "ouroboros.ico"), Ico(sizes, pngs));
        File.WriteAllBytes(Path.Combine(outDir, "ouroboros-512.png"), Render(512));
        Console.WriteLine($"Wrote icons to {Path.GetFullPath(outDir)}");
    }

    static Point P(double cx, double cy, double r, double deg) =>
        new(cx + r * Math.Cos(deg * Math.PI / 180), cy + r * Math.Sin(deg * Math.PI / 180));

    static byte[] Render(int size)
    {
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            double k = size / 256.0, cx = 128 * k, cy = 128 * k, r = 84 * k;
            double body = (size <= 24 ? 40 : 30) * k;
            // Body: a ring from the tail (just after the head) running clockwise almost all the way round,
            // drawn as short segments so it tapers toward the tail.
            const double headAt = -90, gap = 28, sweep = 360 - gap;
            int segs = 90;
            for (int i = 0; i < segs; i++)
            {
                double t0 = i / (double)segs, t1 = (i + 1.15) / segs;
                double a0 = headAt + gap / 2 + 4 + t0 * sweep, a1 = headAt + gap / 2 + 4 + Math.Min(1, t1) * sweep;
                double w = body * (0.38 + 0.62 * Math.Pow(t0, 0.55)); // thin tail -> full body near the head
                var c = Lerp(DeepViolet, Violet, t0);
                var pen = new Pen(new SolidColorBrush(c), w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
                var g = new StreamGeometry();
                using (var ctx = g.Open())
                {
                    ctx.BeginFigure(P(cx, cy, r, a0), false, false);
                    ctx.ArcTo(P(cx, cy, r, a1), new Size(r, r), 0, false, SweepDirection.Clockwise, true, false);
                }
                dc.DrawGeometry(null, pen, g);
            }
            // Head: a pointed wedge on the thick end of the body, pointing clockwise into the tail it bites.
            double hB = headAt - gap / 2 + 2;
            var head = new StreamGeometry();
            using (var ctx = head.Open())
            {
                ctx.BeginFigure(P(cx, cy, r + body * 0.5, hB - 8), true, true);
                ctx.LineTo(P(cx, cy, r + body * 0.95, hB + 4), true, true);
                ctx.QuadraticBezierTo(P(cx, cy, r + body * 0.5, hB + 22), P(cx, cy, r, hB + 27), true, true);
                ctx.QuadraticBezierTo(P(cx, cy, r - body * 0.5, hB + 22), P(cx, cy, r - body * 0.95, hB + 4), true, true);
                ctx.LineTo(P(cx, cy, r - body * 0.5, hB - 8), true, true);
            }
            dc.DrawGeometry(new SolidColorBrush(Violet), null, head);
            if (size >= 48)
                dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(0x0B, 0x0B, 0x0F)), null, P(cx, cy, r + body * 0.32, hB + 8), 5 * k, 5 * k);
        }
        var bmp = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(dv);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var ms = new MemoryStream();
        enc.Save(ms);
        return ms.ToArray();
    }

    static Color Lerp(Color a, Color b, double t) => Color.FromRgb(
        (byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));

    static byte[] Ico(int[] sizes, List<byte[]> pngs)
    {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
        int offset = 6 + 16 * sizes.Length;
        for (int i = 0; i < sizes.Length; i++)
        {
            w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i])); w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
            w.Write((byte)0); w.Write((byte)0); w.Write((short)1); w.Write((short)32);
            w.Write(pngs[i].Length); w.Write(offset);
            offset += pngs[i].Length;
        }
        foreach (var p in pngs) w.Write(p);
        return ms.ToArray();
    }
}
