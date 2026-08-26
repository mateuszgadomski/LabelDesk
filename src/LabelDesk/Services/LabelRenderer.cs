using System.Text;
using LabelDesk.Models;

namespace LabelDesk.Services;

public sealed class LabelRenderer : ILabelRenderer
{
    private readonly IBarcodeService _barcodes;

    public LabelRenderer(IBarcodeService barcodes)
    {
        _barcodes = barcodes;
    }

    public string Render(
        LabelLayout layout,
        IReadOnlyDictionary<string, string> values,
        LabelSize printSize,
        int quantity = 1,
        IReadOnlyDictionary<string, string>? fieldLabels = null)
    {
        quantity = Math.Clamp(quantity, 1, 9999);
        layout.Normalize();
        var labelWidthDots = printSize.WidthDots;
        var labelHeightDots = printSize.HeightDots;
        var marginLeft = (int)Math.Round(layout.ClampedMarginLeftPercent / 100.0 * labelWidthDots);
        var marginRight = (int)Math.Round(layout.ClampedMarginRightPercent / 100.0 * labelWidthDots);
        var marginTop = (int)Math.Round(layout.ClampedMarginTopPercent / 100.0 * labelHeightDots);
        var marginBottom = (int)Math.Round(layout.ClampedMarginBottomPercent / 100.0 * labelHeightDots);
        var contentWidthDots = Math.Max(1, labelWidthDots - marginLeft - marginRight);
        var contentHeightDots = Math.Max(1, labelHeightDots - marginTop - marginBottom);

        var sb = new StringBuilder();
        sb.AppendLine("^XA");
        // UTF-8 character set - matches Encoding.UTF8 bytes sent by WindowsRawPrinterService.
        // (Legacy ^CI19 / CP1250 mismatched UTF-8 wire bytes and garbled Polish glyphs.)
        sb.AppendLine("^CI28");
        sb.AppendLine($"^PW{labelWidthDots}");
        sb.AppendLine($"^LL{labelHeightDots}");
        sb.AppendLine($"^PQ{quantity},0,1,Y");

        layout.PackRows(values);
        var colGapDefault = layout.ColumnGapPercent / 100.0 * contentWidthDots;

        foreach (var row in layout.Rows)
        {
            row.Normalize();
            var rowTop = marginTop + (int)Math.Round(row.YPercent / 100.0 * contentHeightDots);
            var rowHeight = Math.Max(1, (int)Math.Round(row.HeightPercent / 100.0 * contentHeightDots));
            var topMargin = (row.DividerTop ? Math.Max(row.ClampedMarginTopPercent, 1.5) : row.ClampedMarginTopPercent) / 100.0 * contentHeightDots;
            var bottomMargin = (row.DividerBottom ? Math.Max(row.ClampedMarginBottomPercent, 1.5) : row.ClampedMarginBottomPercent) / 100.0 * contentHeightDots;
            var rowInsetTop = (int)Math.Round(topMargin);
            var rowInsetBottom = (int)Math.Round(bottomMargin);
            var usableRowTop = rowTop + rowInsetTop;
            var usableRowHeight = Math.Max(1, rowHeight - rowInsetTop - rowInsetBottom);

            var cols = Math.Clamp(row.Columns.Count, 1, LabelLayout.MaxColumns);
            var (bandXd, bandWd) = row.ResolveBand(marginLeft, contentWidthDots);
            var bandX = (int)Math.Round(bandXd);
            var bandW = Math.Max(1, (int)Math.Round(bandWd));
            var contentRight = marginLeft + contentWidthDots;
            bandX = Math.Clamp(bandX, marginLeft, Math.Max(marginLeft, contentRight - 1));
            if (bandX + bandW > contentRight)
                bandW = Math.Max(1, contentRight - bandX);

            var gapFrac = row.GapPercent > 0 ? row.GapPercent : layout.ColumnGapPercent;
            if (gapFrac <= 0 && colGapDefault > 0)
                gapFrac = layout.ColumnGapPercent;

            var slots = row.ResolveSlots(bandX, bandW, gapFrac);

            for (var colIndex = 0; colIndex < cols; colIndex++)
            {
                var element = row.Columns[colIndex];
                var (slotXd, colWd) = slots[colIndex];
                var slotX = (int)Math.Round(slotXd);
                var colWidth = Math.Max(1, (int)Math.Round(colWd));
                var insetLeft = (int)Math.Round(element.ClampedMarginLeftPercent / 100.0 * colWidth);
                var insetRight = (int)Math.Round(element.ClampedMarginRightPercent / 100.0 * colWidth);
                var insetTop = (int)Math.Round(element.ClampedMarginTopPercent / 100.0 * usableRowHeight);
                var insetBottom = (int)Math.Round(element.ClampedMarginBottomPercent / 100.0 * usableRowHeight);

                var drawX = slotX + insetLeft;
                var drawY = usableRowTop + insetTop;
                var drawW = Math.Max(1, colWidth - insetLeft - insetRight);
                var drawH = Math.Max(1, usableRowHeight - insetTop - insetBottom);

                if (element.Kind == LayoutElementKind.Barcode)
                {
                    values.TryGetValue(element.FieldKey ?? string.Empty, out var rawBarcode);
                    var text = rawBarcode ?? element.FieldKey ?? string.Empty;
                    AppendBarcode(sb, element, text, drawX, drawY, drawW, drawH);
                }
                else
                {
                    values.TryGetValue(element.FieldKey ?? string.Empty, out var rawText);
                    var text = rawText ?? (string.IsNullOrWhiteSpace(element.FieldKey) ? string.Empty : element.FieldKey);
                    if (string.IsNullOrWhiteSpace(text))
                        continue;
                    string? label = null;
                    if (!string.IsNullOrWhiteSpace(element.FieldKey))
                        fieldLabels?.TryGetValue(element.FieldKey, out label);
                    var parts = LabelFieldDisplay.BuildTextParts(element, text, label);
                    var font = LabelFontMetrics.FontHeightDots(element.FontSizePt, layout, printSize);
                    AppendText(sb, element, parts, drawX, drawY, drawW, drawH, font, layout, printSize);
                }
            }

            if (row.DividerTop || row.DividerBottom)
            {
                var thicknessPt = row.DividerThicknessPt > 0 ? row.DividerThicknessPt : 0.5;
                var thicknessDots = Math.Max(1, (int)Math.Round(thicknessPt * (printSize.Dpi / 72.0)));
                var divWidthFrac = Math.Clamp((row.DividerWidthPercent > 0 ? row.DividerWidthPercent : 80.0), 1.0, 100.0) / 100.0;
                var divWd = bandW * divWidthFrac;
                var divXd = bandX + (bandW - divWd) / 2.0;
                var divX = (int)Math.Round(divXd);
                var divW = Math.Max(1, (int)Math.Round(divWd));

                if (row.DividerTop)
                {
                    var divY = (int)Math.Round(rowTop + (topMargin / 2.0) - (thicknessDots / 2.0));
                    sb.AppendLine($"^FO{divX},{divY}^GB{divW},{thicknessDots},{thicknessDots}^FS");
                }
                if (row.DividerBottom)
                {
                    var divY = (int)Math.Round((rowTop + rowHeight) - (bottomMargin / 2.0) - (thicknessDots / 2.0));
                    sb.AppendLine($"^FO{divX},{divY}^GB{divW},{thicknessDots},{thicknessDots}^FS");
                }
            }
        }

        sb.AppendLine("^XZ");
        return sb.ToString();
    }

    private static void AppendText(
        StringBuilder sb,
        LayoutElement element,
        LabelTextParts parts,
        int x,
        int y,
        int width,
        int height,
        int font,
        LabelLayout layout,
        LabelSize printSize)
    {
        element.NormalizeFont();
        var align = element.Alignment switch
        {
            LabelTextAlignment.Center => "C",
            LabelTextAlignment.Right => "R",
            _ => "L"
        };

        var fontOpt = LabelFontCatalog.Resolve(element.FontFamily);
        var letter = string.IsNullOrWhiteSpace(fontOpt.ZplLetter) ? "0" : fontOpt.ZplLetter;
        var heightDots = font;
        var widthDots = element.FontBold ? Math.Max(font, (int)Math.Round(font * 1.12)) : font;

        // FB max lines from measured wraps (not residual slot height) to avoid phantom blank lines.
        var plainForLines = FormattedTextHelper.StripMarkdown(parts.FullText);
        var measuredLines = EstimateWrappedLines(plainForLines, width, heightDots, element.FontBold);
        var contentHeight = Math.Min(height, measuredLines * heightDots);
        var originY = BarcodeGeometry.AlignedOriginY(element.VerticalAlignment, y, height, contentHeight);
        var lines = Math.Max(1, Math.Min(measuredLines, Math.Max(1, (y + height - originY) / Math.Max(1, heightDots))));

        if (parts.HasGeneratedPrefix && parts.PrefixOnNewLine)
        {
            var prefixFontOpt = LabelFontCatalog.Resolve(parts.PrefixFontFamily);
            var prefixLetter = string.IsNullOrWhiteSpace(prefixFontOpt.ZplLetter) ? letter : prefixFontOpt.ZplLetter;
            var prefixHeight = Math.Max(1, LabelFontMetrics.FontHeightDots(parts.PrefixFontSizePt, layout, printSize));
            var prefixWidth = parts.PrefixBold
                ? Math.Max(prefixHeight, (int)Math.Round(prefixHeight * 1.12))
                : prefixHeight;
            var valueWidth = element.FontBold ? Math.Max(heightDots, (int)Math.Round(heightDots * 1.12)) : heightDots;
            var escapedPrefix = EscapeTextFd(parts.PrefixText);
            var escapedValue = EscapeTextFd(parts.ValueText);
            var valueLines = EstimateWrappedLines(
                FormattedTextHelper.StripMarkdown(parts.ValueText),
                width,
                heightDots,
                element.FontBold);
            var blockHeight = prefixHeight + (valueLines * heightDots);
            contentHeight = Math.Min(height, blockHeight);
            originY = BarcodeGeometry.AlignedOriginY(element.VerticalAlignment, y, height, contentHeight);
            var remainingForValue = Math.Max(1, (y + height - (originY + prefixHeight)) / Math.Max(1, heightDots));
            var fbValueLines = Math.Max(1, Math.Min(valueLines, remainingForValue));

            // Correct ZPL order: ^FO -> ^A (font) -> ^FB (field block) -> ^FD -> ^FS
            sb.AppendLine($"^FO{x},{originY}^A{prefixLetter}N,{prefixHeight},{prefixWidth}^FB{width},1,0,{align},0^FD{escapedPrefix}^FS");
            var secondY = originY + prefixHeight;
            if (secondY < y + height)
                sb.AppendLine($"^FO{x},{secondY}^A{letter}N,{heightDots},{valueWidth}^FB{width},{fbValueLines},0,{align},0^FD{escapedValue}^FS");

            if (parts.PrefixUnderline)
            {
                var prefixLineY = originY + Math.Min(height - 2, prefixHeight + 1);
                var prefixThickness = Math.Max(1, prefixHeight / 18);
                sb.AppendLine($"^FO{x},{prefixLineY}^GB{width},{prefixThickness},{prefixThickness}^FS");
            }

            if (element.FontUnderline && secondY < y + height)
            {
                var valueLineY = secondY + Math.Min(height - 2, heightDots + 1);
                var valueThickness = Math.Max(1, heightDots / 18);
                sb.AppendLine($"^FO{x},{valueLineY}^GB{width},{valueThickness},{valueThickness}^FS");
            }
            return;
        }

        var escaped = EscapeTextFd(parts.FullText);

        // Correct ZPL order: ^FO -> ^A (font) -> ^FB (field block) -> ^FD -> ^FS
        void WriteAt(int ox, int oy)
        {
            sb.AppendLine(
                $"^FO{ox},{oy}^A{letter}N,{heightDots},{widthDots}^FB{width},{lines},0,{align},0^FD{escaped}^FS");
        }

        WriteAt(x, originY);
        if (element.FontBold)
            WriteAt(x + 1, originY);

        if (element.FontUnderline)
        {
            var lineY = originY + Math.Min(height - 2, heightDots + 1);
            var thickness = Math.Max(1, heightDots / 18);
            sb.AppendLine($"^FO{x},{lineY}^GB{width},{thickness},{thickness}^FS");
        }
    }

    /// <summary>
    /// Estimates ^A0 wrap lines for a field block. Uses ~0.5em average glyph width (Zebra scalable font).
    /// </summary>
    private static int EstimateWrappedLines(string text, int widthDots, int fontHeightDots, bool bold)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 1;

        var avgChar = Math.Max(1, (int)Math.Round(fontHeightDots * (bold ? 0.56 : 0.50)));
        var maxChars = Math.Max(1, widthDots / avgChar);
        var paragraphs = text.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n');
        var total = 0;
        foreach (var para in paragraphs)
        {
            if (string.IsNullOrEmpty(para))
            {
                total += 1;
                continue;
            }

            var words = para.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
            {
                total += 1;
                continue;
            }

            var lineChars = 0;
            var lines = 1;
            foreach (var word in words)
            {
                var len = word.Length;
                if (lineChars == 0)
                {
                    lineChars = len;
                    if (len > maxChars)
                    {
                        lines += (len - 1) / maxChars;
                        lineChars = len % maxChars;
                        if (lineChars == 0)
                            lineChars = maxChars;
                    }
                }
                else if (lineChars + 1 + len <= maxChars)
                {
                    lineChars += 1 + len;
                }
                else
                {
                    lines += 1;
                    lineChars = len;
                    if (len > maxChars)
                    {
                        lines += (len - 1) / maxChars;
                        lineChars = len % maxChars;
                        if (lineChars == 0)
                            lineChars = maxChars;
                    }
                }
            }

            total += lines;
        }

        return Math.Max(1, total);
    }

    private void AppendBarcode(
        StringBuilder sb,
        LayoutElement element,
        string text,
        int x,
        int y,
        int width,
        int height)
    {
        var normalized = _barcodes.Normalize(text);
        var value = normalized.IsSuccess ? normalized.Value : text.Trim();
        var symbology = _barcodes.Detect(value);
        var hr = element.ShowHumanReadable ? "Y" : "N";

        var (module, _, estimatedWidth, barHeight, _) =
            BarcodeGeometry.Measure(symbology, value, width, height);
        var barcodeX = BarcodeGeometry.AlignedOriginX(element.Alignment, x, width, estimatedWidth);
        var barcodeY = BarcodeGeometry.AlignedOriginY(element.VerticalAlignment, y, height, barHeight);

        if (symbology == BarcodeSymbology.Ean13)
            sb.AppendLine($"^FO{barcodeX},{barcodeY}^BY{module}^BEN,{barHeight},{hr},N^FD{EscapeBarcodeFd(value)}^FS");
        else
            sb.AppendLine($"^FO{barcodeX},{barcodeY}^BY{module}^BCN,{barHeight},{hr},N,N^FD{EscapeBarcodeFd(value)}^FS");
    }

    private static string EscapeTextFd(string value)
    {
        var stripped = FormattedTextHelper.StripMarkdown(value);
        // Replace ZPL control characters; non-ASCII (Polish etc.) passed as raw UTF-8 with ^CI28
        return stripped
            .Replace("\r\n", @"\&", StringComparison.Ordinal)
            .Replace("\n", @"\&", StringComparison.Ordinal)
            .Replace("\r", @"\&", StringComparison.Ordinal)
            .Replace("^", " ", StringComparison.Ordinal)
            .Replace("~", " ", StringComparison.Ordinal);
    }

    private static string EscapeBarcodeFd(string value) =>
        value.Replace("^", " ", StringComparison.Ordinal)
             .Replace("~", " ", StringComparison.Ordinal)
             .Replace("&", " ", StringComparison.Ordinal);
}
