using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabelDesk.Models;
using ZXing;
using ZXing.Common;
using Result = LabelDesk.Models.Result;

namespace LabelDesk.Services;

public interface ILabelVisualRenderer
{
    DrawingVisual RenderVisual(
        LabelLayout layout,
        LabelSize printSize,
        IReadOnlyDictionary<string, string> values,
        IReadOnlyDictionary<string, string>? fieldLabels = null,
        int widthPx = 0,
        int heightPx = 0);

    BitmapSource RenderBitmap(
        LabelLayout layout,
        LabelSize printSize,
        IReadOnlyDictionary<string, string> values,
        IReadOnlyDictionary<string, string>? fieldLabels = null,
        int widthPx = 0,
        int heightPx = 0);
}

public interface ILabelPdfExportService : ILabelVisualRenderer
{
    /// <summary>
    /// Builds a one-page PDF whose MediaBox is the label size in mm (true 1:1).
    /// Pixels match printer dots at <paramref name="printSize"/> DPI.
    /// </summary>
    Result<byte[]> ExportPdf(
        LabelLayout layout,
        LabelSize printSize,
        IReadOnlyDictionary<string, string> values,
        IReadOnlyDictionary<string, string>? fieldLabels = null);

    /// <summary>
    /// Same raster as PDF/preview, encoded as ZPL <c>^GFA</c> for thermal printers (1:1 glyphs and spacing).
    /// </summary>
    string RenderZplGraphic(
        LabelLayout layout,
        LabelSize printSize,
        IReadOnlyDictionary<string, string> values,
        int quantity = 1,
        IReadOnlyDictionary<string, string>? fieldLabels = null);
}

public sealed class LabelPdfExportService : ILabelPdfExportService
{
    private readonly IBarcodeService _barcodes;

    public LabelPdfExportService(IBarcodeService barcodes)
    {
        _barcodes = barcodes;
    }

    public Result<byte[]> ExportPdf(
        LabelLayout layout,
        LabelSize printSize,
        IReadOnlyDictionary<string, string> values,
        IReadOnlyDictionary<string, string>? fieldLabels = null)
    {
        try
        {
            if (printSize.Dpi <= 0)
                printSize.Dpi = 203;

            layout.Normalize();
            layout.PackRows(values);

            var widthPx = Math.Max(1, printSize.WidthDots);
            var heightPx = Math.Max(1, printSize.HeightDots);
            var bitmap = RenderBitmap(layout, printSize, values, fieldLabels, widthPx, heightPx);
            var rgb = BitmapToRgb(bitmap);
            var pdf = PdfFromRgbImage(rgb, widthPx, heightPx, printSize.WidthMm, printSize.HeightMm);
            return Result.Success(pdf);
        }
        catch (Exception)
        {
            return Result.Failure<byte[]>(ErrorKeys.ExportPdf);
        }
    }

    public string RenderZplGraphic(
        LabelLayout layout,
        LabelSize printSize,
        IReadOnlyDictionary<string, string> values,
        int quantity = 1,
        IReadOnlyDictionary<string, string>? fieldLabels = null)
    {
        if (printSize.Dpi <= 0)
            printSize.Dpi = 203;

        layout.Normalize();
        layout.PackRows(values);

        var widthPx = Math.Max(1, printSize.WidthDots);
        var heightPx = Math.Max(1, printSize.HeightDots);
        var bitmap = RenderBitmap(layout, printSize, values, fieldLabels, widthPx, heightPx);
        return ZplGraphicEncoder.Encode(bitmap, printSize, quantity);
    }

    public DrawingVisual RenderVisual(
        LabelLayout layout,
        LabelSize printSize,
        IReadOnlyDictionary<string, string> values,
        IReadOnlyDictionary<string, string>? fieldLabels = null,
        int widthPx = 0,
        int heightPx = 0)
    {
        if (widthPx <= 0)
            widthPx = Math.Max(1, printSize.WidthDots);
        if (heightPx <= 0)
            heightPx = Math.Max(1, printSize.HeightDots);

        layout.Normalize();
        layout.PackRows(values);

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, widthPx, heightPx));

            var marginLeft = (int)Math.Round(layout.ClampedMarginLeftPercent / 100.0 * widthPx);
            var marginRight = (int)Math.Round(layout.ClampedMarginRightPercent / 100.0 * widthPx);
            var marginTop = (int)Math.Round(layout.ClampedMarginTopPercent / 100.0 * heightPx);
            var marginBottom = (int)Math.Round(layout.ClampedMarginBottomPercent / 100.0 * heightPx);
            var contentWidth = Math.Max(1, widthPx - marginLeft - marginRight);
            var contentHeight = Math.Max(1, heightPx - marginTop - marginBottom);

            var colGapDefault = layout.ColumnGapPercent / 100.0 * contentWidth;

            foreach (var row in layout.Rows)
            {
                row.Normalize();
                var rowTop = marginTop + (int)Math.Round(row.YPercent / 100.0 * contentHeight);
                var rowHeight = Math.Max(1, (int)Math.Round(row.HeightPercent / 100.0 * contentHeight));
                var topMargin = (row.DividerTop ? Math.Max(row.ClampedMarginTopPercent, 1.5) : row.ClampedMarginTopPercent) / 100.0 * contentHeight;
                var bottomMargin = (row.DividerBottom ? Math.Max(row.ClampedMarginBottomPercent, 1.5) : row.ClampedMarginBottomPercent) / 100.0 * contentHeight;
                var rowInsetTop = (int)Math.Round(topMargin);
                var rowInsetBottom = (int)Math.Round(bottomMargin);
                var usableRowTop = rowTop + rowInsetTop;
                var usableRowHeight = Math.Max(1, rowHeight - rowInsetTop - rowInsetBottom);

                var cols = Math.Clamp(row.Columns.Count, 1, LabelLayout.MaxColumns);
                var (bandXd, bandWd) = row.ResolveBand(marginLeft, contentWidth);
                var bandX = (int)Math.Round(bandXd);
                var bandW = Math.Max(1, (int)Math.Round(bandWd));
                var contentRight = marginLeft + contentWidth;
                bandX = Math.Clamp(bandX, marginLeft, Math.Max(marginLeft, contentRight - 1));
                if (bandX + bandW > contentRight)
                    bandW = Math.Max(1, contentRight - bandX);

                var gapFrac = row.GapPercent > 0 ? row.GapPercent : layout.ColumnGapPercent;
                if (gapFrac <= 0 && colGapDefault > 0)
                    gapFrac = colGapDefault / Math.Max(1.0, contentWidth) * 100.0;
                var slots = row.ResolveSlots(bandX, bandW, gapFrac);

                for (var i = 0; i < cols; i++)
                {
                    var element = row.Columns[i];
                    values.TryGetValue(element.FieldKey, out var raw);
                    var text = raw ?? string.Empty;
                    LabelTextParts? textParts = null;
                    if (string.IsNullOrWhiteSpace(text) && element.Kind == LayoutElementKind.Text)
                        text = element.FieldKey;
                    if (string.IsNullOrWhiteSpace(text) && element.Kind == LayoutElementKind.Text)
                        continue;

                    if (element.Kind == LayoutElementKind.Text)
                    {
                        string? label = null;
                        fieldLabels?.TryGetValue(element.FieldKey, out label);
                        textParts = LabelFieldDisplay.BuildTextParts(element, text, label);
                    }

                    var slotX = (int)Math.Round(slots[i].X);
                    var slotY = usableRowTop;
                    var colWidth = Math.Max(1, (int)Math.Round(slots[i].Width));
                    var insetLeft = (int)Math.Round(element.ClampedMarginLeftPercent / 100.0 * colWidth);
                    var insetRight = (int)Math.Round(element.ClampedMarginRightPercent / 100.0 * colWidth);
                    var insetTop = (int)Math.Round(element.ClampedMarginTopPercent / 100.0 * usableRowHeight);
                    var insetBottom = (int)Math.Round(element.ClampedMarginBottomPercent / 100.0 * usableRowHeight);
                    var x = slotX + insetLeft;
                    var y = slotY + insetTop;
                    var w = Math.Max(1, colWidth - insetLeft - insetRight);
                    var h = Math.Max(1, usableRowHeight - insetTop - insetBottom);

                    if (element.Kind == LayoutElementKind.Barcode)
                        DrawBarcode(dc, element, text, x, y, w, h);
                    else
                        DrawText(dc, element, text, textParts, x, y, w, h, layout, printSize);
                }

                if (row.DividerTop || row.DividerBottom)
                {
                    var thicknessPt = row.DividerThicknessPt > 0 ? row.DividerThicknessPt : 0.5;
                    var thicknessPx = Math.Max(0.5, thicknessPt * (printSize.Dpi / 72.0));
                    var dividerPen = new Pen(Brushes.Black, thicknessPx);
                    dividerPen.Freeze();

                    var divWidthFrac = Math.Clamp((row.DividerWidthPercent > 0 ? row.DividerWidthPercent : 80.0), 1.0, 100.0) / 100.0;
                    var divW = bandW * divWidthFrac;
                    var divX = bandX + (bandW - divW) / 2.0;

                    if (row.DividerTop)
                    {
                        var divY = (int)Math.Round(rowTop + (topMargin / 2.0));
                        dc.DrawLine(dividerPen, new Point(divX, divY), new Point(divX + divW, divY));
                    }
                    if (row.DividerBottom)
                    {
                        var divY = (int)Math.Round((rowTop + rowHeight) - (bottomMargin / 2.0));
                        dc.DrawLine(dividerPen, new Point(divX, divY), new Point(divX + divW, divY));
                    }
                }
            }
        }

        return visual;
    }

    public BitmapSource RenderBitmap(
        LabelLayout layout,
        LabelSize printSize,
        IReadOnlyDictionary<string, string> values,
        IReadOnlyDictionary<string, string>? fieldLabels = null,
        int widthPx = 0,
        int heightPx = 0)
    {
        if (widthPx <= 0)
            widthPx = Math.Max(1, printSize.WidthDots);
        if (heightPx <= 0)
            heightPx = Math.Max(1, printSize.HeightDots);

        var visual = RenderVisual(layout, printSize, values, fieldLabels, widthPx, heightPx);
        var bitmap = new RenderTargetBitmap(widthPx, heightPx, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    private static void DrawText(
        DrawingContext dc,
        LayoutElement element,
        string rawText,
        LabelTextParts? textParts,
        int x,
        int y,
        int width,
        int height,
        LabelLayout layout,
        LabelSize printSize)
    {
        element.NormalizeFont();
        var fontOpt = LabelFontCatalog.Resolve(element.FontFamily);
        var fontPx = LabelFontMetrics.FontHeightDots(element.FontSizePt, layout, printSize);
        // Always start from Normal/Normal. Baking Bold/Italic into Typeface fails to synthesize
        // for families without a true bold/italic face (e.g. Plus Jakarta Sans), while
        // SetFontWeight/SetFontStyle below match markdown bold and TextBlock Run behavior.
        var baseTypeface = new Typeface(
            new FontFamily(fontOpt.PreviewFamily),
            FontStyles.Normal,
            FontWeights.Normal,
            FontStretches.Normal);

        var fullText = textParts?.FullText ?? rawText;
        var prefixText = (textParts is { HasGeneratedPrefix: true } && !string.IsNullOrEmpty(textParts.PrefixText))
            ? textParts.PrefixText
            : string.Empty;
        var valueText = (textParts is { HasGeneratedPrefix: true })
            ? textParts.ValueText
            : fullText;

        // Parse markdown spans in valueText
        var valueSpans = FormattedTextHelper.ParseSpans(
            valueText,
            baseBold: element.FontBold,
            baseItalic: element.FontItalic,
            baseUnderline: element.FontUnderline);

        var sbClean = new StringBuilder();
        if (!string.IsNullOrEmpty(prefixText))
        {
            sbClean.Append(prefixText);
            if (textParts!.PrefixOnNewLine)
                sbClean.Append(Environment.NewLine);
        }

        var spanOffsets = new List<(int Start, int Length, StyledTextSpan Span)>();
        foreach (var span in valueSpans)
        {
            var start = sbClean.Length;
            sbClean.Append(span.Text);
            spanOffsets.Add((start, span.Text.Length, span));
        }

        var cleanText = sbClean.ToString();
        if (string.IsNullOrWhiteSpace(cleanText))
            return;

        var ft = new FormattedText(
            cleanText,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            baseTypeface,
            Math.Max(6, fontPx),
            Brushes.Black,
            1.0)
        {
            MaxTextWidth = Math.Max(1, width),
            TextAlignment = element.Alignment switch
            {
                LabelTextAlignment.Center => TextAlignment.Center,
                LabelTextAlignment.Right => TextAlignment.Right,
                _ => TextAlignment.Left
            }
        };

        // Format Prefix if present (family/size first, then weight so style sticks on all faces)
        if (!string.IsNullOrEmpty(prefixText))
        {
            var prefixLength = prefixText.Length;
            if (!string.IsNullOrWhiteSpace(textParts!.PrefixFontFamily))
                ft.SetFontFamily(new FontFamily(LabelFontCatalog.Resolve(textParts.PrefixFontFamily).PreviewFamily), 0, prefixLength);

            if (textParts.PrefixFontSizePt > 0)
            {
                var prefixPx = Math.Max(6, LabelFontMetrics.FontHeightDots(textParts.PrefixFontSizePt, layout, printSize));
                ft.SetFontSize(prefixPx, 0, prefixLength);
            }

            ft.SetFontWeight(textParts.PrefixBold ? FontWeights.Bold : FontWeights.Normal, 0, prefixLength);
            ft.SetFontStyle(textParts.PrefixItalic ? FontStyles.Italic : FontStyles.Normal, 0, prefixLength);
            if (textParts.PrefixUnderline)
                ft.SetTextDecorations(TextDecorations.Underline, 0, prefixLength);
        }

        // Format value spans
        foreach (var (start, len, span) in spanOffsets)
        {
            if (len <= 0) continue;
            ft.SetFontWeight(span.Bold ? FontWeights.Bold : FontWeights.Normal, start, len);
            ft.SetFontStyle(span.Italic ? FontStyles.Italic : FontStyles.Normal, start, len);
            if (span.Underline)
                ft.SetTextDecorations(TextDecorations.Underline, start, len);
        }

        var textH = Math.Ceiling(ft.Height);
        var drawY = BarcodeGeometry.AlignedOriginY(
            element.VerticalAlignment,
            y,
            height,
            (int)Math.Round(textH));

        dc.DrawText(ft, new Point(x, drawY));
    }

    private void DrawBarcode(
        DrawingContext dc,
        LayoutElement element,
        string text,
        int x,
        int y,
        int width,
        int height)
    {
        var normalized = _barcodes.Normalize(text);
        var value = normalized.IsSuccess ? normalized.Value : text.Trim();
        if (string.IsNullOrWhiteSpace(value))
            return;

        var symbology = _barcodes.Detect(value);
        if (symbology == BarcodeSymbology.Unknown)
            symbology = BarcodeSymbology.Code128;

        var (module, _, barWidth, barHeight, fitScale) = BarcodeGeometry.Measure(symbology, value, width, height);
        var drawWidth = barWidth * fitScale;
        var barcodeX = BarcodeGeometry.AlignedOriginX(
            element.Alignment,
            x,
            width,
            (int)Math.Round(drawWidth));
        var barcodeY = BarcodeGeometry.AlignedOriginY(element.VerticalAlignment, y, height, barHeight);

        BitMatrix? matrix = null;
        try
        {
            var format = symbology == BarcodeSymbology.Ean13 ? BarcodeFormat.EAN_13 : BarcodeFormat.CODE_128;
            matrix = new BarcodeWriterGeneric
            {
                Format = format,
                Options = new EncodingOptions { Width = 1, Height = 1, Margin = 0, PureBarcode = true }
            }.Encode(value);
        }
        catch
        {
            return;
        }

        if (matrix is null || matrix.Width <= 0)
            return;

        var showHri = element.ShowHumanReadable;
        var hriH = (int)Math.Round(BarcodeGeometry.HriBand(barHeight, showHri));
        var barsH = Math.Max(4, barHeight - hriH);
        var moduleScale = drawWidth / matrix.Width;

        for (var col = 0; col < matrix.Width; col++)
        {
            if (!matrix[col, 0])
                continue;
            var run = 1;
            while (col + run < matrix.Width && matrix[col + run, 0])
                run++;
            dc.DrawRectangle(
                Brushes.Black,
                null,
                new Rect(barcodeX + col * moduleScale, barcodeY, moduleScale * run, barsH));
            col += run - 1;
        }

        if (showHri)
        {
            var fontSize = BarcodeGeometry.HriFontSize(hriH);
            var ft = new FormattedText(
                value,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Consolas"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
                fontSize,
                Brushes.Black,
                1.0)
            {
                MaxTextWidth = Math.Max(1, drawWidth),
                TextAlignment = TextAlignment.Center
            };
            dc.DrawText(ft, new Point(barcodeX, barcodeY + barsH + 1));
        }

        _ = module;
    }

    private static byte[] BitmapToRgb(BitmapSource source)
    {
        var converted = new FormatConvertedBitmap(source, PixelFormats.Rgb24, null, 0);
        var stride = converted.PixelWidth * 3;
        var pixels = new byte[stride * converted.PixelHeight];
        converted.CopyPixels(pixels, stride, 0);
        return pixels;
    }

    /// <summary>Minimal PDF 1.4: one page = label mm, full-bleed RGB image.</summary>
    internal static byte[] PdfFromRgbImage(byte[] rgb, int widthPx, int heightPx, double widthMm, double heightMm)
    {
        var pageW = widthMm / 25.4 * 72.0;
        var pageH = heightMm / 25.4 * 72.0;
        var compressed = Deflate(rgb);

        using var ms = new MemoryStream();
        void Write(string s)
        {
            var bytes = Encoding.ASCII.GetBytes(s);
            ms.Write(bytes, 0, bytes.Length);
        }

        Write("%PDF-1.4\n");
        var offsets = new long[6];

        offsets[1] = ms.Position;
        Write("1 0 obj<< /Type /Catalog /Pages 2 0 R >>endobj\n");

        offsets[2] = ms.Position;
        Write("2 0 obj<< /Type /Pages /Kids [3 0 R] /Count 1 >>endobj\n");

        offsets[3] = ms.Position;
        Write(
            $"3 0 obj<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {F(pageW)} {F(pageH)}] " +
            $"/Resources << /XObject << /Im0 4 0 R >> >> /Contents 5 0 R >>endobj\n");

        offsets[4] = ms.Position;
        Write(
            $"4 0 obj<< /Type /XObject /Subtype /Image /Width {widthPx} /Height {heightPx} " +
            $"/ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /FlateDecode /Length {compressed.Length} >>stream\n");
        ms.Write(compressed, 0, compressed.Length);
        Write("\nendstream\nendobj\n");

        offsets[5] = ms.Position;
        var content = $"q {F(pageW)} 0 0 {F(pageH)} 0 0 cm /Im0 Do Q\n";
        var contentBytes = Encoding.ASCII.GetBytes(content);
        Write($"5 0 obj<< /Length {contentBytes.Length} >>stream\n");
        ms.Write(contentBytes, 0, contentBytes.Length);
        Write("endstream\nendobj\n");

        var xref = ms.Position;
        Write($"xref\n0 6\n0000000000 65535 f \n");
        for (var i = 1; i <= 5; i++)
            Write($"{offsets[i]:D10} 00000 n \n");
        Write($"trailer<< /Size 6 /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return ms.ToArray();
    }

    private static byte[] Deflate(byte[] data)
    {
        using var output = new MemoryStream();
        // PDF FlateDecode expects zlib wrapper; DeflateStream alone is raw deflate.
        // Write zlib header + deflate + adler32.
        output.WriteByte(0x78);
        output.WriteByte(0x9C);
        using (var deflate = new DeflateStream(output, CompressionLevel.Optimal, leaveOpen: true))
            deflate.Write(data, 0, data.Length);

        var adler = Adler32(data);
        output.WriteByte((byte)((adler >> 24) & 0xFF));
        output.WriteByte((byte)((adler >> 16) & 0xFF));
        output.WriteByte((byte)((adler >> 8) & 0xFF));
        output.WriteByte((byte)(adler & 0xFF));
        return output.ToArray();
    }

    private static uint Adler32(byte[] data)
    {
        uint a = 1, b = 0;
        foreach (var t in data)
        {
            a = (a + t) % 65521;
            b = (b + a) % 65521;
        }

        return (b << 16) | a;
    }

    private static string F(double value) =>
        value.ToString("0.###", CultureInfo.InvariantCulture);
}
