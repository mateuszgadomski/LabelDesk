using System.Text;
using FluentAssertions;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.Tests;

public class LabelPdfExportTests
{
    [Fact]
    public void PdfFromRgbImage_writes_pdf_header_and_page_size()
    {
        var rgb = new byte[3 * 10 * 10];
        for (var i = 0; i < rgb.Length; i++)
            rgb[i] = 255;

        var pdf = LabelPdfExportService.PdfFromRgbImage(rgb, 10, 10, widthMm: 100, heightMm: 50);
        var text = Encoding.ASCII.GetString(pdf);

        text.Should().StartWith("%PDF-1.4");
        text.Should().Contain("%%EOF");
        text.Should().Contain("/MediaBox");
        // 100mm ≈ 283.46 pt, 50mm ≈ 141.73 pt
        text.Should().Contain("283.465");
        text.Should().Contain("141.732");
    }

    [Fact]
    public void ExportPdf_renders_sample_label()
    {
        var sut = new LabelPdfExportService(new BarcodeService());
        var layout = DataBootstrapper.CreateTeaLayout();
        var size = new LabelSize { WidthMm = 100, HeightMm = 100, Dpi = 203 };
        var values = DataBootstrapper.CreateSampleValues(DataBootstrapper.CreateTeaType());

        var result = sut.ExportPdf(layout, size, values, LabelFieldDisplay.LabelsFromFields(DataBootstrapper.CreateTeaType().Fields));

        result.IsSuccess.Should().BeTrue();
        result.Value.Length.Should().BeGreaterThan(100);
        Encoding.ASCII.GetString(result.Value.AsSpan(0, 8).ToArray()).Should().Be("%PDF-1.4");
    }

    [Fact]
    public void RenderBitmap_layout_font_bold_uses_heavier_ink_than_regular()
    {
        var size = new LabelSize { WidthMm = 50, HeightMm = 20, Dpi = 203 };
        var values = new Dictionary<string, string> { ["name"] = "Herbata Earl Grey" };
        var sut = new LabelPdfExportService(new BarcodeService());

        var regular = CountBlackDots(sut.RenderBitmap(BuildTextLayout(fontBold: false, prefixBold: false, showPrefix: false), size, values));
        var bold = CountBlackDots(sut.RenderBitmap(BuildTextLayout(fontBold: true, prefixBold: false, showPrefix: false), size, values));

        bold.Should().BeGreaterThan(regular, "layout FontBold must embolden via SetFontWeight, not only Typeface");
    }

    [Fact]
    public void RenderBitmap_prefix_bold_adds_ink_when_value_is_regular()
    {
        var size = new LabelSize { WidthMm = 60, HeightMm = 20, Dpi = 203 };
        var values = new Dictionary<string, string> { ["composition"] = "czarna" };
        var labels = new Dictionary<string, string> { ["composition"] = "Sklad" };
        var sut = new LabelPdfExportService(new BarcodeService());

        var plain = CountBlackDots(sut.RenderBitmap(
            BuildTextLayout(fontBold: false, prefixBold: false, showPrefix: true, fieldKey: "composition"),
            size, values, labels));
        var prefixBold = CountBlackDots(sut.RenderBitmap(
            BuildTextLayout(fontBold: false, prefixBold: true, showPrefix: true, fieldKey: "composition"),
            size, values, labels));

        prefixBold.Should().BeGreaterThan(plain);
    }

    private static LabelLayout BuildTextLayout(
        bool fontBold,
        bool prefixBold,
        bool showPrefix,
        string fieldKey = "name") =>
        new()
        {
            DesignWidthMm = 60,
            DesignHeightMm = 20,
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
                            FieldKey = fieldKey,
                            FontSizePt = 14,
                            FontFamily = "Segoe UI",
                            FontBold = fontBold,
                            ShowPrefix = showPrefix,
                            PrefixBold = showPrefix ? prefixBold : null,
                            PrefixUseColon = true,
                            VerticalAlignment = LabelVerticalAlignment.Center,
                            Alignment = LabelTextAlignment.Left
                        }
                    ]
                }
            ]
        };

    private static int CountBlackDots(System.Windows.Media.Imaging.BitmapSource bitmap)
    {
        var w = bitmap.PixelWidth;
        var h = bitmap.PixelHeight;
        var mono = ZplGraphicEncoder.ToMonochromeBytes(bitmap, w, h);
        var count = 0;
        foreach (var b in mono)
        {
            for (var bit = 0; bit < 8; bit++)
            {
                if ((b & (0x80 >> bit)) != 0)
                    count++;
            }
        }

        return count;
    }
}
