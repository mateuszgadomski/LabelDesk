using LabelDesk.Models;

namespace LabelDesk.Services;

public static class LabelFieldDisplay
{
    /// <summary>
    /// Builds printable/preview text. When <see cref="LayoutElement.ShowPrefix"/> is on for text,
    /// prefixes with the field display name (e.g. "Composition: Black tea").
    /// </summary>
    public static string FormatText(LayoutElement element, string rawValue, string? displayName)
        => BuildTextParts(element, rawValue, displayName).FullText;

    public static LabelTextParts BuildTextParts(LayoutElement element, string rawValue, string? displayName)
    {
        var text = rawValue ?? string.Empty;
        if (element.Kind == LayoutElementKind.Barcode || !element.EffectiveShowPrefix)
            return LabelTextParts.Plain(text);

        var prefix = NormalizePrefix(displayName);
        if (string.IsNullOrWhiteSpace(prefix) || string.IsNullOrWhiteSpace(text))
            return LabelTextParts.Plain(text);

        if (StartsWithExistingPrefix(text, prefix))
            return LabelTextParts.Plain(text);

        var separator = element.PrefixUseColon ? ":" : string.Empty;

        if (element.PrefixOnNewLine)
        {
            var prefixLine = $"{prefix}{separator}";
            return LabelTextParts.WithPrefix(
                $"{prefixLine}{Environment.NewLine}{text}",
                prefixLine,
                text,
                prefixOnNewLine: true,
                prefixBold: element.EffectivePrefixBold,
                prefixItalic: element.EffectivePrefixItalic,
                prefixUnderline: element.EffectivePrefixUnderline,
                prefixFontSizePt: element.EffectivePrefixFontSizePt,
                prefixFontFamily: element.EffectivePrefixFontFamily,
                prefixUsesColon: element.PrefixUseColon);
        }

        var inlinePrefix = string.IsNullOrEmpty(separator)
            ? $"{prefix} "
            : $"{prefix}{separator} ";
        return LabelTextParts.WithPrefix(
            $"{inlinePrefix}{text}",
            inlinePrefix,
            text,
            prefixOnNewLine: false,
            prefixBold: element.EffectivePrefixBold,
            prefixItalic: element.EffectivePrefixItalic,
            prefixUnderline: element.EffectivePrefixUnderline,
            prefixFontSizePt: element.EffectivePrefixFontSizePt,
            prefixFontFamily: element.EffectivePrefixFontFamily,
            prefixUsesColon: element.PrefixUseColon);
    }

    private static bool StartsWithExistingPrefix(string text, string prefix)
    {
        var value = text.TrimStart();
        if (value.Length < prefix.Length)
            return false;

        if (!value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return false;

        if (value.Length == prefix.Length)
            return true;

        var i = prefix.Length;
        var hadWhitespace = false;
        while (i < value.Length && char.IsWhiteSpace(value[i]))
        {
            hadWhitespace = true;
            i++;
        }
        if (i >= value.Length)
            return true;

        if (hadWhitespace)
            return true;

        var separator = value[i];
        if (separator is ':' or '：' or '-' or '–' or '—')
            return true;

        return false;
    }

    private static string NormalizePrefix(string? displayName)
    {
        var prefix = (displayName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(prefix))
            return string.Empty;

        while (prefix.Length > 0)
        {
            var last = prefix[^1];
            if (last is ':' or '：' or '-' or '–' or '—' || char.IsWhiteSpace(last))
            {
                prefix = prefix[..^1].TrimEnd();
                continue;
            }

            break;
        }

        return prefix;
    }

    public static Dictionary<string, string> LabelsFromFields(IEnumerable<LabelField>? fields)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (fields is null)
            return map;

        foreach (var field in fields)
        {
            if (string.IsNullOrWhiteSpace(field.Key))
                continue;
            var name = (field.DisplayName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(name))
                continue;
            map[field.Key] = name;
        }

        return map;
    }
}

public sealed record LabelTextParts(
    string FullText,
    string PrefixText,
    string ValueText,
    bool HasGeneratedPrefix,
    bool PrefixOnNewLine,
    bool PrefixBold,
    bool PrefixItalic,
    bool PrefixUnderline,
    double PrefixFontSizePt,
    string PrefixFontFamily,
    bool PrefixUsesColon)
{
    public static LabelTextParts Plain(string text) =>
        new(
            text,
            string.Empty,
            string.Empty,
            false,
            false,
            false,
            false,
            false,
            0,
            string.Empty,
            true);

    public static LabelTextParts WithPrefix(
        string fullText,
        string prefixText,
        string valueText,
        bool prefixOnNewLine,
        bool prefixBold,
        bool prefixItalic,
        bool prefixUnderline,
        double prefixFontSizePt,
        string prefixFontFamily,
        bool prefixUsesColon) =>
        new(
            fullText,
            prefixText,
            valueText,
            true,
            prefixOnNewLine,
            prefixBold,
            prefixItalic,
            prefixUnderline,
            prefixFontSizePt,
            prefixFontFamily,
            prefixUsesColon);
}
