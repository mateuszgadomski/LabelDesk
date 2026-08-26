using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FluentAssertions;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.Tests;

public class ZplGraphicEncoderTests
{
    [Fact]
    public void Encode_emits_gfa_graphic_matching_label_size()
    {
        var size = new LabelSize { WidthMm = 50, HeightMm = 30, Dpi = 203 };
        var bmp = CreateSolidBitmap(size.WidthDots, size.HeightDots, Colors.Black);
        var zpl = ZplGraphicEncoder.Encode(bmp, size, quantity: 2);

        zpl.Should().Contain("^XA");
        zpl.Should().Contain($"^PW{size.WidthDots}");
        zpl.Should().Contain($"^LL{size.HeightDots}");
        zpl.Should().Contain("^PQ2,");
        zpl.Should().Contain("^GFA,");
        zpl.Should().Contain("^XZ");
        zpl.Should().NotContain("^FD");
        zpl.Should().NotContain("^CI");
    }

    [Fact]
    public void ToMonochromeBytes_sets_bits_for_dark_pixels()
    {
        var bmp = CreateSolidBitmap(8, 1, Colors.Black);
        var bytes = ZplGraphicEncoder.ToMonochromeBytes(bmp, 8, 1);
        bytes.Should().Equal(0xFF);
    }

    [Fact]
    public void ToMonochromeBytes_clears_bits_for_white_pixels()
    {
        var bmp = CreateSolidBitmap(8, 1, Colors.White);
        var bytes = ZplGraphicEncoder.ToMonochromeBytes(bmp, 8, 1);
        bytes.Should().Equal(0x00);
    }

    [Fact]
    public void RenderZplGraphic_includes_polish_content_as_pixels_not_fd_text()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 50,
            DesignHeightMm = 30,
            MarginPercent = 0,
            Rows =
            [
                new LayoutRow
                {
                    HeightPercent = 100,
                    AutoHeight = false,
                    Columns =
                    [
                        new LayoutElement
                        {
                            Kind = LayoutElementKind.Text,
                            FieldKey = "name",
                            FontSizePt = 14,
                            ShowPrefix = false,
                            VerticalAlignment = LabelVerticalAlignment.Top
                        }
                    ]
                }
            ]
        };
        var size = new LabelSize { WidthMm = 50, HeightMm = 30, Dpi = 203 };
        var sut = new LabelPdfExportService(new BarcodeService());
        var zpl = sut.RenderZplGraphic(
            layout,
            size,
            new Dictionary<string, string> { ["name"] = "Zażółć gęślą jaźń" });

        zpl.Should().Contain("^GFA,");
        zpl.Should().NotContain("Zażółć");
        zpl.Should().NotContain("^FD");
    }

    private static BitmapSource CreateSolidBitmap(int width, int height, Color color)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
            dc.DrawRectangle(new SolidColorBrush(color), null, new Rect(0, 0, width, height));

        var bmp = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(visual);
        bmp.Freeze();
        return bmp;
    }
}
