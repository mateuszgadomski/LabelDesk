using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabelDesk.Models;

namespace LabelDesk.Services;

/// <summary>
/// Encodes a label bitmap as ZPL <c>^GFA</c> so thermal output matches preview/PDF pixels 1:1
/// (including Polish glyphs and text spacing).
/// </summary>
public static class ZplGraphicEncoder
{
    /// <summary>Luminance below this value becomes a black printer dot.</summary>
    public const byte BlackThreshold = 160;

    public static string Encode(
        BitmapSource bitmap,
        LabelSize printSize,
        int quantity = 1)
    {
        ArgumentNullException.ThrowIfNull(bitmap);

        quantity = Math.Clamp(quantity, 1, 9999);
        var width = Math.Max(1, printSize.WidthDots);
        var height = Math.Max(1, printSize.HeightDots);

        var mono = ToMonochromeBytes(bitmap, width, height);
        var bytesPerRow = (width + 7) / 8;
        var totalBytes = bytesPerRow * height;
        if (mono.Length != totalBytes)
            throw new InvalidOperationException("Graphic byte length mismatch.");

        var hex = Convert.ToHexString(mono);
        var sb = new StringBuilder(hex.Length + 96);
        sb.AppendLine("^XA");
        sb.AppendLine($"^PW{width}");
        sb.AppendLine($"^LL{height}");
        sb.AppendLine($"^PQ{quantity},0,1,Y");
        sb.AppendLine($"^FO0,0^GFA,{totalBytes},{totalBytes},{bytesPerRow},{hex}^FS");
        sb.AppendLine("^XZ");
        return sb.ToString();
    }

    /// <summary>Packs black pixels as 1-bits, MSB first per ZPL graphic field row.</summary>
    public static byte[] ToMonochromeBytes(BitmapSource source, int width, int height)
    {
        var scaled = EnsureSize(source, width, height);
        var bgra = new FormatConvertedBitmap(scaled, PixelFormats.Bgra32, null, 0);
        bgra.Freeze();

        var stride = width * 4;
        var pixels = new byte[stride * height];
        bgra.CopyPixels(pixels, stride, 0);

        var bytesPerRow = (width + 7) / 8;
        var data = new byte[bytesPerRow * height];

        for (var y = 0; y < height; y++)
        {
            var rowOffset = y * bytesPerRow;
            var pxRow = y * stride;
            for (var x = 0; x < width; x++)
            {
                var i = pxRow + (x * 4);
                var b = pixels[i];
                var g = pixels[i + 1];
                var r = pixels[i + 2];
                var a = pixels[i + 3];
                if (a < 16)
                    continue;

                // Rec. 601 luminance; dark ink becomes set bits for thermal.
                var lum = (int)(0.299 * r + 0.587 * g + 0.114 * b);
                if (lum >= BlackThreshold)
                    continue;

                data[rowOffset + (x >> 3)] |= (byte)(0x80 >> (x & 7));
            }
        }

        return data;
    }

    private static BitmapSource EnsureSize(BitmapSource source, int width, int height)
    {
        if (source.PixelWidth == width && source.PixelHeight == height)
            return source;

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawImage(source, new Rect(0, 0, width, height));
        }

        var target = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        target.Render(visual);
        target.Freeze();
        return target;
    }
}
