// Renders the OUROBOROS monogram icon to PNG sizes and a multi-size .ico. Run: dotnet run --project tools/IconGen -- <outDir>
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

static class Program
{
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

    static byte[] Render(int size)
    {
        // Plain monogram: a dark rounded tile with the letter O. No serpent symbol.
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            double k = size / 256.0;
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(0x12, 0x13, 0x16)), new Pen(new SolidColorBrush(Color.FromRgb(0x2C, 0x2F, 0x35)), Math.Max(1, 6 * k)),
                new Rect(6 * k, 6 * k, 244 * k, 244 * k), 52 * k, 52 * k);
            var text = new FormattedText("O", System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 170 * k,
                new SolidColorBrush(Color.FromRgb(0xEC, 0xED, 0xEF)), 1.0);
            dc.DrawText(text, new Point((256 * k - text.Width) / 2, (256 * k - text.Height) / 2));
        }
        var bmp = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(dv);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var ms = new MemoryStream();
        enc.Save(ms);
        return ms.ToArray();
    }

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
