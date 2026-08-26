namespace LabelDesk.Models;

public sealed class LayoutRow
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];

    /// <summary>Optional display name; empty falls back to "Row N" in the editor.</summary>
    public string Name { get; set; } = string.Empty;

    public double YPercent { get; set; }
    public double HeightPercent { get; set; } = 10;

    /// <summary>Whether row height is automatically calculated from element content font size / height.</summary>
    public bool AutoHeight { get; set; }

    /// <summary>Row band width as % of content width (default 100 = full width).</summary>
    public double WidthPercent { get; set; } = 100;

    /// <summary>Horizontal placement of the row band within the content area.</summary>
    public LabelTextAlignment Alignment { get; set; } = LabelTextAlignment.Center;

    /// <summary>How columns are distributed inside the row band.</summary>
    public RowJustify Justify { get; set; } = RowJustify.Fill;

    public double GapPercent { get; set; } = LabelLayout.DefaultGapPercent;
    public List<LayoutElement> Columns { get; set; } = [];

    /// <summary>Uniform margin inset for the row band (% of label content width/height).</summary>
    public double MarginPercent { get; set; }

    /// <summary>Top inset as % of label content height. Null means inherit <see cref="MarginPercent"/>.</summary>
    public double? MarginTopPercent { get; set; }

    /// <summary>Bottom inset as % of label content height. Null means inherit <see cref="MarginPercent"/>.</summary>
    public double? MarginBottomPercent { get; set; }

    /// <summary>Left inset as % of label content width. Null means inherit <see cref="MarginPercent"/>.</summary>
    public double? MarginLeftPercent { get; set; }

    /// <summary>Right inset as % of label content width. Null means inherit <see cref="MarginPercent"/>.</summary>
    public double? MarginRightPercent { get; set; }

    /// <summary>Draw decorative horizontal divider line above the row.</summary>
    public bool DividerTop { get; set; }

    /// <summary>Draw decorative horizontal divider line below the row.</summary>
    public bool DividerBottom { get; set; }

    /// <summary>Divider line thickness in points (default 0.5 pt for a fine subtle line).</summary>
    public double DividerThicknessPt { get; set; } = 0.5;

    /// <summary>Divider line width as a % of the row width (default 80.0% centered).</summary>
    public double DividerWidthPercent { get; set; } = 80.0;

    [System.Text.Json.Serialization.JsonIgnore]
    public double ClampedMarginTopPercent => Math.Clamp(MarginTopPercent ?? MarginPercent, 0, 20);

    [System.Text.Json.Serialization.JsonIgnore]
    public double ClampedMarginBottomPercent => Math.Clamp(MarginBottomPercent ?? MarginPercent, 0, 20);

    [System.Text.Json.Serialization.JsonIgnore]
    public double ClampedMarginLeftPercent => Math.Clamp(MarginLeftPercent ?? MarginPercent, 0, 20);

    [System.Text.Json.Serialization.JsonIgnore]
    public double ClampedMarginRightPercent => Math.Clamp(MarginRightPercent ?? MarginPercent, 0, 20);

    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasRowMargin =>
        ClampedMarginTopPercent > 0.5
        || ClampedMarginBottomPercent > 0.5
        || ClampedMarginLeftPercent > 0.5
        || ClampedMarginRightPercent > 0.5;

    public void NormalizeMargins()
    {
        MarginPercent = Math.Clamp(MarginPercent, 0, 20);
        MarginTopPercent = Math.Clamp(MarginTopPercent ?? MarginPercent, 0, 20);
        MarginBottomPercent = Math.Clamp(MarginBottomPercent ?? MarginPercent, 0, 20);
        MarginLeftPercent = Math.Clamp(MarginLeftPercent ?? MarginPercent, 0, 20);
        MarginRightPercent = Math.Clamp(MarginRightPercent ?? MarginPercent, 0, 20);
    }

    public double CalculateAutoHeightPercent(
        double contentHeightMm,
        IReadOnlyDictionary<string, string>? sampleValues = null,
        double contentWidthMm = 100.0)
    {
        var hMm = contentHeightMm > 0 ? contentHeightMm : 100.0;
        var wMm = contentWidthMm > 0 ? contentWidthMm : 100.0;
        var maxRequiredHeightPct = 4.0;

        var (_, bandW) = ResolveBand(0, wMm);
        var colsCount = Math.Max(1, Columns.Count);

        foreach (var col in Columns)
        {
            if (col.Kind == LayoutElementKind.Barcode)
            {
                var barcodeMm = col.HeightMm > 10 ? col.HeightMm : 14.0;
                var barcodePct = Math.Clamp((barcodeMm / hMm * 100.0), 18.0, 50.0);
                maxRequiredHeightPct = Math.Max(maxRequiredHeightPct, barcodePct);
            }
            else
            {
                var fontPt = Math.Max(6, col.FontSizePt);
                var prefixPt = col.EffectiveShowPrefix ? Math.Max(6, col.EffectivePrefixFontSizePt) : 0;

                string? textValue = null;
                if (sampleValues is not null && !string.IsNullOrWhiteSpace(col.FieldKey) && sampleValues.TryGetValue(col.FieldKey, out var val))
                {
                    textValue = val;
                }
                else if (!string.IsNullOrWhiteSpace(col.FieldKey))
                {
                    textValue = col.FieldKey;
                }

                var colSlotWMm = Math.Max(5.0, (bandW / colsCount) * (col.WidthPercent > 0 ? (col.WidthPercent / 100.0 * colsCount) : 1.0));
                var colUsableWMm = Math.Max(5.0, colSlotWMm * (1.0 - (col.ClampedMarginLeftPercent + col.ClampedMarginRightPercent) / 100.0));

                double totalTextHeightMm;
                if (col.PrefixOnNewLine && col.EffectiveShowPrefix)
                {
                    var prefixLabel = !string.IsNullOrWhiteSpace(col.FieldKey) ? col.FieldKey! : "Label";
                    var prefixText = col.PrefixUseColon ? $"{prefixLabel}:" : prefixLabel;
                    var prefixH = LabelTextMeasure.MeasureHeightMm(
                        prefixText,
                        prefixPt,
                        col.EffectivePrefixFontFamily,
                        col.EffectivePrefixBold,
                        col.EffectivePrefixItalic,
                        colUsableWMm);
                    var valueH = LabelTextMeasure.MeasureHeightMm(
                        textValue ?? string.Empty,
                        fontPt,
                        col.FontFamily,
                        col.FontBold,
                        col.FontItalic,
                        colUsableWMm);
                    totalTextHeightMm = prefixH + valueH;
                }
                else
                {
                    string fullTextToMeasure;
                    if (col.EffectiveShowPrefix && !col.PrefixOnNewLine)
                    {
                        var prefixLabel = !string.IsNullOrWhiteSpace(col.FieldKey) ? col.FieldKey! : "Label";
                        var inlinePrefix = col.PrefixUseColon
                            ? $"{prefixLabel}: "
                            : $"{prefixLabel} ";
                        fullTextToMeasure = $"{inlinePrefix}{textValue}";
                    }
                    else
                    {
                        fullTextToMeasure = textValue ?? string.Empty;
                    }

                    totalTextHeightMm = LabelTextMeasure.MeasureHeightMm(
                        fullTextToMeasure,
                        fontPt,
                        col.FontFamily,
                        col.FontBold,
                        col.FontItalic,
                        colUsableWMm);
                }

                if (totalTextHeightMm <= 0)
                    totalTextHeightMm = fontPt * 0.3528;

                // Element top/bottom margins are % of the slot height, so required slot height scales by (1 - elementMarginPct / 100)
                var elementMarginPct = col.ClampedMarginTopPercent + col.ClampedMarginBottomPercent;
                var elementUsableRatio = Math.Max(0.2, 1.0 - (elementMarginPct / 100.0));
                var colRequiredHeightMm = totalTextHeightMm / elementUsableRatio;

                var textPct = (colRequiredHeightMm / hMm) * 100.0;
                maxRequiredHeightPct = Math.Max(maxRequiredHeightPct, textPct);
            }
        }

        var topMarginPct = DividerTop ? Math.Max(ClampedMarginTopPercent, 1.5) : ClampedMarginTopPercent;
        var bottomMarginPct = DividerBottom ? Math.Max(ClampedMarginBottomPercent, 1.5) : ClampedMarginBottomPercent;
        var rowMarginPct = topMarginPct + bottomMarginPct;
        var neededTotalPct = maxRequiredHeightPct + rowMarginPct;
        return Math.Clamp(Math.Round(neededTotalPct, 1), 4, 100);
    }

    public void Normalize()
    {
        Name = (Name ?? string.Empty).Trim();
        NormalizeMargins();
        GapPercent = Math.Clamp(GapPercent, 0, 20);
        YPercent = Math.Clamp(YPercent, 0, 100);
        HeightPercent = Math.Clamp(HeightPercent, 1, 100);
        WidthPercent = Math.Clamp(WidthPercent <= 0 ? 100 : WidthPercent, 1, 100);
        if (!Enum.IsDefined(Justify))
            Justify = RowJustify.Fill;

        if (Columns.Count == 0)
            Columns.Add(new LayoutElement());
        while (Columns.Count > LabelLayout.MaxColumns)
            Columns.RemoveAt(Columns.Count - 1);

        foreach (var col in Columns)
        {
            col.NormalizeMargins();
            col.NormalizeFont();
        }
    }

    /// <summary>Horizontal band for this row within the content area.</summary>
    public (double X, double Width) ResolveBand(double contentLeft, double contentWidth)
    {
        var pct = Math.Clamp(WidthPercent <= 0 ? 100 : WidthPercent, 1, 100);
        var rawBandW = Math.Max(1, contentWidth * pct / 100.0);
        var rawBandX = Alignment switch
        {
            LabelTextAlignment.Center => contentLeft + (contentWidth - rawBandW) / 2.0,
            LabelTextAlignment.Right => contentLeft + contentWidth - rawBandW,
            _ => contentLeft
        };

        var insetLeft = ClampedMarginLeftPercent / 100.0 * contentWidth;
        var insetRight = ClampedMarginRightPercent / 100.0 * contentWidth;
        var bandX = rawBandX + insetLeft;
        var bandW = Math.Max(1, rawBandW - insetLeft - insetRight);
        return (bandX, bandW);
    }

    /// <summary>
    /// Column slots inside the band. Each column uses <see cref="LayoutElement.WidthPercent"/>
    /// as % of the band (0 = auto). Widths are scaled down when they would overlap.
    /// </summary>
    public (double X, double Width)[] ResolveSlots(double bandX, double bandW, double fallbackGapPercent)
    {
        var cols = Math.Clamp(Columns.Count, 1, LabelLayout.MaxColumns);
        var gapPct = GapPercent > 0 ? GapPercent : Math.Clamp(fallbackGapPercent, 0, 20);
        var fixedGap = gapPct / 100.0 * bandW;
        var useFixedGaps = Justify is RowJustify.Fill or RowJustify.Start or RowJustify.Center or RowJustify.End
                           || cols == 1;
        var gapsTotal = useFixedGaps ? fixedGap * Math.Max(0, cols - 1) : 0;
        var available = Math.Max(1, bandW - gapsTotal);

        var widths = ResolveColumnWidths(cols, available, bandW);
        var sumW = 0.0;
        for (var i = 0; i < cols; i++)
            sumW += widths[i];

        if (sumW + gapsTotal > bandW && sumW > 0)
        {
            var scale = Math.Max(0.01, (bandW - gapsTotal) / sumW);
            for (var i = 0; i < cols; i++)
                widths[i] = Math.Max(1, widths[i] * scale);
            sumW = 0;
            for (var i = 0; i < cols; i++)
                sumW += widths[i];
            if (useFixedGaps)
            {
                fixedGap *= scale;
                gapsTotal = fixedGap * Math.Max(0, cols - 1);
            }
        }

        var free = Math.Max(0, bandW - sumW - (useFixedGaps ? gapsTotal : 0));
        // When Space* modes: free is bandW - sumW (gapsTotal was 0)
        if (!useFixedGaps)
            free = Math.Max(0, bandW - sumW);

        var slots = new (double X, double Width)[cols];
        double start;
        double stepGap;

        switch (Justify)
        {
            case RowJustify.Center when cols > 1:
                start = bandX + (bandW - sumW - gapsTotal) / 2.0;
                stepGap = fixedGap;
                break;
            case RowJustify.End when cols > 1:
                start = bandX + bandW - sumW - gapsTotal;
                stepGap = fixedGap;
                break;
            case RowJustify.SpaceBetween when cols > 1:
                start = bandX;
                stepGap = free / (cols - 1);
                break;
            case RowJustify.SpaceAround when cols > 1:
                stepGap = free / cols;
                start = bandX + stepGap / 2.0;
                break;
            case RowJustify.SpaceEvenly when cols > 1:
                stepGap = free / (cols + 1);
                start = bandX + stepGap;
                break;
            default: // Fill, Start, or single column
                start = bandX;
                stepGap = useFixedGaps ? fixedGap : 0;
                break;
        }

        var x = start;
        for (var i = 0; i < cols; i++)
        {
            slots[i] = (x, widths[i]);
            x += widths[i] + (i < cols - 1 ? stepGap : 0);
        }

        return slots;
    }

    /// <summary>Max width % this column may take without overlapping siblings (gap reserved).</summary>
    public double MaxWidthPercentFor(int columnIndex, double fallbackGapPercent)
    {
        var cols = Math.Clamp(Columns.Count, 1, LabelLayout.MaxColumns);
        if (cols <= 1 || columnIndex < 0 || columnIndex >= cols)
            return 100;

        var gapPct = GapPercent > 0 ? GapPercent : Math.Clamp(fallbackGapPercent, 0, 20);
        var useFixedGaps = Justify is RowJustify.Fill or RowJustify.Start or RowJustify.Center or RowJustify.End;
        var gapReserve = useFixedGaps ? gapPct * (cols - 1) : 0;
        var others = 0.0;
        for (var i = 0; i < cols; i++)
        {
            if (i == columnIndex)
                continue;
            var pct = Columns[i].WidthPercent;
            others += pct > 0 ? pct : 1;
        }

        return Math.Max(1, Math.Round(100 - gapReserve - others, 1));
    }

    /// <summary>Clamp one column width % so columns cannot overlap.</summary>
    public double ClampWidthPercent(int columnIndex, double desiredPercent, double fallbackGapPercent)
    {
        if (desiredPercent <= 0)
            return 0;

        var max = MaxWidthPercentFor(columnIndex, fallbackGapPercent);
        return Math.Clamp(Math.Round(desiredPercent, 1), 1, max);
    }

    private double[] ResolveColumnWidths(int cols, double available, double bandW)
    {
        var widths = new double[cols];
        var auto = new List<int>(cols);
        var fixedSum = 0.0;

        for (var i = 0; i < cols; i++)
        {
            var pct = Columns[i].WidthPercent;
            if (pct <= 0)
            {
                auto.Add(i);
                continue;
            }

            widths[i] = available * Math.Clamp(pct, 1, 100) / 100.0;
            fixedSum += widths[i];
        }

        if (auto.Count == 0)
            return widths;

        if (Justify == RowJustify.Fill || cols == 1)
        {
            var rem = Math.Max(0, available - fixedSum);
            var each = Math.Max(1, rem / auto.Count);
            foreach (var i in auto)
                widths[i] = each;
            return widths;
        }

        // Pack modes: auto columns share an 80% pack budget (or remaining if smaller).
        var packBudget = Math.Min(bandW * 0.8, Math.Max(0, available - fixedSum));
        var eachPacked = Math.Max(1, packBudget / auto.Count);
        foreach (var i in auto)
            widths[i] = eachPacked;
        return widths;
    }

    public LayoutRow Clone() => new()
    {
        Id = Id,
        Name = Name,
        YPercent = YPercent,
        HeightPercent = HeightPercent,
        AutoHeight = AutoHeight,
        WidthPercent = WidthPercent,
        Alignment = Alignment,
        Justify = Justify,
        GapPercent = GapPercent,
        MarginPercent = MarginPercent,
        MarginTopPercent = MarginTopPercent,
        MarginBottomPercent = MarginBottomPercent,
        MarginLeftPercent = MarginLeftPercent,
        MarginRightPercent = MarginRightPercent,
        DividerTop = DividerTop,
        DividerBottom = DividerBottom,
        DividerThicknessPt = DividerThicknessPt,
        DividerWidthPercent = DividerWidthPercent,
        Columns = Columns.Select(c => c.Clone()).ToList()
    };
}
