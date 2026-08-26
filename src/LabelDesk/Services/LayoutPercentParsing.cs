namespace LabelDesk.Services;

/// <summary>Layout gap / font size text parsing for PL/EN decimal typing.</summary>
public static class LayoutPercentParsing
{
    /// <summary>Accepts both comma and period decimals (PL/EN typing).</summary>
    public static bool TryParseLayoutPercent(string? value, out double percent)
    {
        percent = 0;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        // Normalize PL comma decimals so CI (en-US) and local PL both accept "0,5" / "1.5".
        var normalized = value.Trim().Replace(',', '.');
        return double.TryParse(
            normalized,
            System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture,
            out percent);
    }

    public static string FormatLayoutPercent(double percent) =>
        Math.Round(percent, 1).ToString("0.#", System.Globalization.CultureInfo.CurrentCulture);

    public static bool TryParseFontSize(string? value, out double pt)
    {
        pt = 0;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        return double.TryParse(
                   value.Trim().Replace(',', '.'),
                   System.Globalization.NumberStyles.Float,
                   System.Globalization.CultureInfo.InvariantCulture,
                   out pt);
    }

    public static string FormatFontSize(double pt) =>
        Math.Round(pt).ToString(System.Globalization.CultureInfo.CurrentCulture);
}
