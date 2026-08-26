using System.Globalization;
using System.Windows;
using System.Windows.Media;
using LabelDesk.Services;

namespace LabelDesk.Models;

/// <summary>
/// Shared WPF text measurement so auto-height, preview, and PDF use the same wrap/height model.
/// </summary>
public static class LabelTextMeasure
{
    private const double ReferenceDpi = 203;

    /// <summary>
    /// Measured text block height in mm for the given usable width (word wrap + hard newlines).
    /// </summary>
    public static double MeasureHeightMm(
        string text,
        double fontSizePt,
        string? fontFamily,
        bool bold,
        bool italic,
        double maxWidthMm)
    {
        var clean = FormattedTextHelper.StripMarkdown(text ?? string.Empty);
        if (string.IsNullOrWhiteSpace(clean))
            return 0;

        var pt = Math.Clamp(fontSizePt, 1, LabelFontCatalog.AbsoluteMaxFontSizePt);
        var fontDots = Math.Max(1, (int)Math.Round(pt * (ReferenceDpi / 72.0)));
        var maxWidthDots = Math.Max(1.0, maxWidthMm / 25.4 * ReferenceDpi);

        var family = LabelFontCatalog.Resolve(fontFamily).PreviewFamily;
        var typeface = new Typeface(
            new FontFamily(family),
            italic ? FontStyles.Italic : FontStyles.Normal,
            bold ? FontWeights.Bold : FontWeights.Normal,
            FontStretches.Normal);

        var ft = new FormattedText(
            clean,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            typeface,
            fontDots,
            Brushes.Black,
            1.0)
        {
            MaxTextWidth = maxWidthDots
        };

        // At least one line of the nominal pt size (matches ^A0 / FontHeightDots pitch).
        return Math.Max(pt * 0.3528, ft.Height / ReferenceDpi * 25.4);
    }
}
