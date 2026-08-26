using System.Windows.Media;

namespace LabelDesk.Models;

/// <summary>Windows font family choice. Preview, PDF, and thermal graphic print use the same face; text-ZPL fallback maps to scalable ^A0.</summary>
public sealed record LabelFontOption(
    string Id,
    string DisplayName,
    string PreviewFamily,
    string ZplLetter);

public static class LabelFontCatalog
{
    public const string DefaultId = "Segoe UI";
    public const double MinFontSizePt = 6;
    public const double AbsoluteMaxFontSizePt = 120;

    private static readonly Dictionary<string, string> LegacyZebraToFamily =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["0"] = "Segoe UI",
            ["A"] = "Consolas",
            ["B"] = "Consolas",
            ["D"] = "Arial",
            ["E"] = "Arial",
            ["F"] = "Arial Black"
        };

    private static readonly string[] PreferredOrder =
    [
        "Segoe UI",
        "Arial",
        "Calibri",
        "Tahoma",
        "Verdana",
        "Times New Roman",
        "Georgia",
        "Consolas",
        "Courier New",
        "Trebuchet MS",
        "Microsoft Sans Serif",
        "Arial Black"
    ];

    public static IReadOnlyList<LabelFontOption> All { get; } = CreateCatalog();

    public static LabelFontOption Resolve(string? id)
    {
        var key = CanonicalFamily(id);
        var match = All.FirstOrDefault(f => string.Equals(f.Id, key, StringComparison.OrdinalIgnoreCase));
        if (match is not null)
            return match;

        if (string.IsNullOrWhiteSpace(key))
            return All[0];

        return new LabelFontOption(key, key, key, "0");
    }

    public static string NormalizeId(string? id) => Resolve(id).Id;

    private static string CanonicalFamily(string? id)
    {
        var key = (id ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(key))
            return DefaultId;
        if (LegacyZebraToFamily.TryGetValue(key, out var mapped))
            return mapped;
        return key;
    }

    private static IReadOnlyList<LabelFontOption> CreateCatalog()
    {
        List<string> families;
        try
        {
            families = Fonts.SystemFontFamilies
                .Select(f => f.Source)
                .Where(s => !string.IsNullOrWhiteSpace(s)
                            && !s.Contains('#', StringComparison.Ordinal)
                            && !s.Contains('/', StringComparison.Ordinal))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(s => s, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }
        catch
        {
            families = PreferredOrder.ToList();
        }

        if (families.Count == 0)
            families = [DefaultId];

        var remaining = new HashSet<string>(families, StringComparer.OrdinalIgnoreCase);
        var list = new List<LabelFontOption>(families.Count);

        foreach (var name in PreferredOrder)
        {
            if (!remaining.Remove(name))
                continue;
            list.Add(new LabelFontOption(name, name, name, "0"));
        }

        foreach (var name in families)
        {
            if (!remaining.Contains(name))
                continue;
            list.Add(new LabelFontOption(name, name, name, "0"));
        }

        if (list.Count == 0)
            list.Add(new LabelFontOption(DefaultId, DefaultId, DefaultId, "0"));

        return list;
    }
}

/// <summary>Shared pt ↔ printer-dots math so preview matches ZPL scale.</summary>
public static class LabelFontMetrics
{
    public static double ScaleFactor(LabelLayout layout, LabelSize printSize)
    {
        var designW = Math.Max(0.1, layout.DesignWidthMm);
        var designH = Math.Max(0.1, layout.DesignHeightMm);
        var scaleX = printSize.WidthMm / designW;
        var scaleY = printSize.HeightMm / designH;
        return (scaleX + scaleY) / 2.0;
    }

    public static int Dpi(LabelSize printSize) => printSize.Dpi <= 0 ? 203 : printSize.Dpi;

    /// <summary>Font height in printer dots (same formula as ZPL ^A0N,h,w).</summary>
    public static int FontHeightDots(double fontSizePt, LabelLayout layout, LabelSize printSize)
    {
        var pt = Math.Clamp(fontSizePt, 1, LabelFontCatalog.AbsoluteMaxFontSizePt);
        var dots = (int)Math.Round(pt * ScaleFactor(layout, printSize) * (Dpi(printSize) / 72.0));
        return Math.Max(1, dots);
    }

    /// <summary>Largest pt that still fits in <paramref name="contentHeightDots"/> (one line).</summary>
    public static double MaxFontSizePtForHeight(
        double contentHeightDots,
        LabelLayout layout,
        LabelSize printSize,
        double fitFactor = 1.0)
    {
        var scale = ScaleFactor(layout, printSize);
        var factor = scale * (Dpi(printSize) / 72.0);
        if (factor <= 0.0001)
            return LabelFontCatalog.MinFontSizePt;

        var usable = Math.Max(1, contentHeightDots * Math.Clamp(fitFactor, 0.5, 1.0));
        var maxPt = usable / factor;
        return Math.Clamp(
            Math.Floor(maxPt),
            LabelFontCatalog.MinFontSizePt,
            LabelFontCatalog.AbsoluteMaxFontSizePt);
    }

    /// <summary>WPF DIPs for preview given canvas height vs print label height in dots.</summary>
    public static double PreviewFontDip(
        double fontSizePt,
        LabelLayout layout,
        LabelSize printSize,
        double canvasHeight)
    {
        var labelDots = Math.Max(1, printSize.HeightDots);
        var fontDots = FontHeightDots(fontSizePt, layout, printSize);
        return Math.Max(8, fontDots * (canvasHeight / labelDots));
    }
}
