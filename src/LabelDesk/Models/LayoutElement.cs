namespace LabelDesk.Models;

public sealed class LayoutElement
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public LayoutElementKind Kind { get; set; } = LayoutElementKind.Text;
    public string FieldKey { get; set; } = string.Empty;

    /// <summary>Legacy flat X; ignored for row/column layouts.</summary>
    public double XPercent { get; set; }

    /// <summary>
    /// Column width as % of the parent row band. 0 = auto (equal share / pack).
    /// When columns would overlap, widths are scaled down at resolve time.
    /// </summary>
    public double WidthPercent { get; set; }

    public double YMm { get; set; }
    public double HeightMm { get; set; } = 8;
    public double XMm { get; set; }
    public double WidthMm { get; set; }

    /// <summary>Legacy uniform inset (% of slot). Used when a side is unset.</summary>
    public double MarginPercent { get; set; }

    /// <summary>Top inset as % of slot height. Null means inherit <see cref="MarginPercent"/>.</summary>
    public double? MarginTopPercent { get; set; }

    /// <summary>Bottom inset as % of slot height. Null means inherit <see cref="MarginPercent"/>.</summary>
    public double? MarginBottomPercent { get; set; }

    /// <summary>Left inset as % of slot width. Null means inherit <see cref="MarginPercent"/>.</summary>
    public double? MarginLeftPercent { get; set; }

    /// <summary>Right inset as % of slot width. Null means inherit <see cref="MarginPercent"/>.</summary>
    public double? MarginRightPercent { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public double ClampedMarginTopPercent => ClampMargin(MarginTopPercent ?? MarginPercent);

    [System.Text.Json.Serialization.JsonIgnore]
    public double ClampedMarginBottomPercent => ClampMargin(MarginBottomPercent ?? MarginPercent);

    [System.Text.Json.Serialization.JsonIgnore]
    public double ClampedMarginLeftPercent => ClampMargin(MarginLeftPercent ?? MarginPercent);

    [System.Text.Json.Serialization.JsonIgnore]
    public double ClampedMarginRightPercent => ClampMargin(MarginRightPercent ?? MarginPercent);

    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasElementMargin =>
        ClampedMarginTopPercent > 0.5
        || ClampedMarginBottomPercent > 0.5
        || ClampedMarginLeftPercent > 0.5
        || ClampedMarginRightPercent > 0.5;

    public double FontSizePt { get; set; } = 14;

    /// <summary>Windows font family name (e.g. Arial). Legacy Zebra letters (0/A/B/…) map via <see cref="LabelFontCatalog"/>.</summary>
    public string FontFamily { get; set; } = LabelFontCatalog.DefaultId;

    public bool FontBold { get; set; }
    public bool FontItalic { get; set; }
    public bool FontUnderline { get; set; }

    public LabelTextAlignment Alignment { get; set; } = LabelTextAlignment.Center;

    /// <summary>Vertical placement of content inside the element slot (preview + print).</summary>
    public LabelVerticalAlignment VerticalAlignment { get; set; } = LabelVerticalAlignment.Center;

    public bool ShowHumanReadable { get; set; } = true;

    /// <summary>
    /// When true, text fields print/preview as "{DisplayName}: {value}".
    /// Defaults to false (prefix disabled by default).
    /// </summary>
    public bool? ShowPrefix { get; set; } = false;

    /// <summary>
    /// When true, prefix and value render on separate lines ("Label:" then value).
    /// </summary>
    public bool PrefixOnNewLine { get; set; }

    /// <summary>
    /// When true, generated prefix includes ":" separator.
    /// </summary>
    public bool PrefixUseColon { get; set; } = true;

    /// <summary>
    /// Optional prefix bold override. Null = follow <see cref="FontBold"/> (legacy behavior).
    /// </summary>
    public bool? PrefixBold { get; set; }

    /// <summary>
    /// Optional prefix italic override. Null = follow <see cref="FontItalic"/> (legacy behavior).
    /// </summary>
    public bool? PrefixItalic { get; set; }

    /// <summary>
    /// Optional prefix underline override. Null = follow <see cref="FontUnderline"/> (legacy behavior).
    /// </summary>
    public bool? PrefixUnderline { get; set; }

    /// <summary>
    /// Optional prefix font size override in pt. Null = follow <see cref="FontSizePt"/>.
    /// </summary>
    public double? PrefixFontSizePt { get; set; }

    /// <summary>
    /// Optional prefix font family override. Null/empty = follow <see cref="FontFamily"/>.
    /// </summary>
    public string? PrefixFontFamily { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool EffectiveShowPrefix => ShowPrefix ?? false;

    [System.Text.Json.Serialization.JsonIgnore]
    public bool EffectivePrefixBold => PrefixBold ?? FontBold;

    [System.Text.Json.Serialization.JsonIgnore]
    public bool EffectivePrefixItalic => PrefixItalic ?? FontItalic;

    [System.Text.Json.Serialization.JsonIgnore]
    public bool EffectivePrefixUnderline => PrefixUnderline ?? FontUnderline;

    [System.Text.Json.Serialization.JsonIgnore]
    public double EffectivePrefixFontSizePt =>
        Math.Clamp(PrefixFontSizePt ?? FontSizePt, LabelFontCatalog.MinFontSizePt, LabelFontCatalog.AbsoluteMaxFontSizePt);

    [System.Text.Json.Serialization.JsonIgnore]
    public string EffectivePrefixFontFamily =>
        string.IsNullOrWhiteSpace(PrefixFontFamily)
            ? FontFamily
            : LabelFontCatalog.NormalizeId(PrefixFontFamily);

    public void NormalizeMargins()
    {
        MarginPercent = ClampMargin(MarginPercent);
        MarginTopPercent = ClampMargin(MarginTopPercent ?? MarginPercent);
        MarginBottomPercent = ClampMargin(MarginBottomPercent ?? MarginPercent);
        MarginLeftPercent = ClampMargin(MarginLeftPercent ?? MarginPercent);
        MarginRightPercent = ClampMargin(MarginRightPercent ?? MarginPercent);
        MarginPercent = ClampedMarginLeftPercent;
    }

    public void NormalizeFont()
    {
        FontFamily = LabelFontCatalog.NormalizeId(FontFamily);
        FontSizePt = Math.Clamp(FontSizePt, LabelFontCatalog.MinFontSizePt, LabelFontCatalog.AbsoluteMaxFontSizePt);
        if (!string.IsNullOrWhiteSpace(PrefixFontFamily))
            PrefixFontFamily = LabelFontCatalog.NormalizeId(PrefixFontFamily);
        if (PrefixFontSizePt.HasValue)
            PrefixFontSizePt = Math.Clamp(
                PrefixFontSizePt.Value,
                LabelFontCatalog.MinFontSizePt,
                LabelFontCatalog.AbsoluteMaxFontSizePt);
    }

    private static double ClampMargin(double value) => Math.Clamp(value, 0, LabelLayout.MaxMarginPercent);

    public void EnsurePercents(double designWidthMm)
    {
        var width = Math.Max(0.1, designWidthMm);
        if (WidthMm > 0.01)
        {
            var fromMm = WidthMm / width * 100.0;
            if (WidthPercent <= 0 || (Math.Abs(WidthPercent - 100) < 0.01 && Math.Abs(fromMm - 100) > 1))
                WidthPercent = fromMm;
        }

        if (WidthPercent <= 0)
            WidthPercent = 100;

        if (XMm > 0.01 && XPercent <= 0)
            XPercent = XMm / width * 100.0;

        WidthPercent = Math.Clamp(WidthPercent, 1, 100);
        XPercent = Math.Clamp(XPercent, 0, 100);
        if (XPercent + WidthPercent > 100)
            XPercent = Math.Max(0, 100 - WidthPercent);
    }

    public LayoutElement Clone() => new()
    {
        Id = Id,
        Kind = Kind,
        FieldKey = FieldKey,
        FontSizePt = FontSizePt,
        FontFamily = FontFamily,
        FontBold = FontBold,
        FontItalic = FontItalic,
        FontUnderline = FontUnderline,
        Alignment = Alignment,
        VerticalAlignment = VerticalAlignment,
        ShowHumanReadable = ShowHumanReadable,
        ShowPrefix = ShowPrefix,
        PrefixOnNewLine = PrefixOnNewLine,
        PrefixUseColon = PrefixUseColon,
        PrefixBold = PrefixBold,
        PrefixItalic = PrefixItalic,
        PrefixUnderline = PrefixUnderline,
        PrefixFontSizePt = PrefixFontSizePt,
        PrefixFontFamily = PrefixFontFamily,
        MarginPercent = MarginPercent,
        MarginTopPercent = MarginTopPercent,
        MarginBottomPercent = MarginBottomPercent,
        MarginLeftPercent = MarginLeftPercent,
        MarginRightPercent = MarginRightPercent,
        XPercent = XPercent,
        WidthPercent = WidthPercent,
        YMm = YMm,
        HeightMm = HeightMm,
        XMm = XMm,
        WidthMm = WidthMm
    };
}
