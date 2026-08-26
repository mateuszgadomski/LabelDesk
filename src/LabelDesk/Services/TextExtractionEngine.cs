using System.Text.RegularExpressions;
using LabelDesk.Models;

namespace LabelDesk.Services;

public interface ITextExtractionEngine
{
    string Extract(string? rawValue, TextExtractionRule rule);
}

public sealed class TextExtractionEngine : ITextExtractionEngine
{
    private static readonly char[] WordSeparators = [' ', '\t', '\r', '\n'];

    public string Extract(string? rawValue, TextExtractionRule rule)
    {
        if (rule.RuleType == ExtractionRuleType.FixedValue)
            return rule.FallbackValue ?? string.Empty;

        if (string.IsNullOrWhiteSpace(rawValue))
            return rule.FallbackValue ?? string.Empty;

        var text = rawValue;
        string result;

        try
        {
            result = rule.RuleType switch
            {
                ExtractionRuleType.EntireValue => StripHtml(text),
                ExtractionRuleType.FixedValue => rule.FallbackValue ?? string.Empty,
                ExtractionRuleType.AfterText => ExtractAfter(text, rule),
                ExtractionRuleType.BetweenTexts => ExtractBetween(text, rule),
                ExtractionRuleType.RemovePrefix => ExtractRemovePrefix(text, rule),
                ExtractionRuleType.WordSlice => ExtractWordSlice(text, rule),
                ExtractionRuleType.Regex => ExtractRegex(text, rule),
                _ => StripHtml(text)
            };
        }
        catch
        {
            result = string.Empty;
        }

        result = StripHtml(result);

        if (rule.TrimWhitespace)
            result = result.Trim();

        if (string.IsNullOrEmpty(result) && !string.IsNullOrEmpty(rule.FallbackValue))
            result = rule.FallbackValue;

        return result;
    }

    public static string StripHtml(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        if (!input.Contains('<') && !input.Contains('&') && !input.Contains('\u00A0'))
            return input.Trim();

        var text = input;
        text = Regex.Replace(text, @"<(br|p|div|li|tr)[^>]*>", "\n", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"</(p|div|li|tr|ul|ol|table|h\d)>", "\n", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"<[^>]+>", string.Empty);
        text = text.Replace("&nbsp;", " ").Replace("\u00A0", " ");
        text = System.Net.WebUtility.HtmlDecode(text);
        text = Regex.Replace(text, @"[ \t]+", " ");
        text = Regex.Replace(text, @"\n\s*\n+", "\n");

        return text.Trim();
    }

    private static string ExtractAfter(string text, TextExtractionRule rule)
    {
        if (string.IsNullOrWhiteSpace(rule.StartMarker))
            return ApplyWordCount(StripHtml(text), rule.WordCount);

        var cleanText = StripHtml(text);
        var index = cleanText.IndexOf(rule.StartMarker, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            index = text.IndexOf(rule.StartMarker, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
                return string.Empty;

            var rawSub = text[(index + rule.StartMarker.Length)..];
            cleanText = StripHtml(rawSub);
            index = 0;
        }
        else
        {
            cleanText = cleanText[(index + rule.StartMarker.Length)..].Trim();
        }

        // If there's a subsequent section / paragraph (newline), take the paragraph
        if (rule.WordCount == 0)
        {
            var nextNewline = cleanText.IndexOf('\n');
            if (nextNewline > 0)
                cleanText = cleanText[..nextNewline].Trim();
        }

        return ApplyWordCount(cleanText, rule.WordCount);
    }

    private static string ExtractBetween(string text, TextExtractionRule rule)
    {
        var cleanText = StripHtml(text);
        var startIndex = 0;

        if (!string.IsNullOrWhiteSpace(rule.StartMarker))
        {
            var foundStart = cleanText.IndexOf(rule.StartMarker, StringComparison.OrdinalIgnoreCase);
            if (foundStart < 0)
                return string.Empty;

            startIndex = foundStart + rule.StartMarker.Length;
        }

        var remaining = cleanText[startIndex..].Trim();
        if (string.IsNullOrWhiteSpace(rule.EndMarker))
        {
            if (rule.WordCount == 0)
            {
                var nextNewline = remaining.IndexOf('\n');
                if (nextNewline > 0)
                    remaining = remaining[..nextNewline].Trim();
            }
            return ApplyWordCount(remaining, rule.WordCount);
        }

        var endIndex = remaining.IndexOf(rule.EndMarker, StringComparison.OrdinalIgnoreCase);
        var extracted = endIndex >= 0 ? remaining[..endIndex] : remaining;

        return ApplyWordCount(extracted.Trim(), rule.WordCount);
    }

    private static string ExtractRemovePrefix(string text, TextExtractionRule rule)
    {
        var cleanText = StripHtml(text);
        var result = cleanText;
        if (!string.IsNullOrWhiteSpace(rule.PrefixToRemove))
        {
            var trimmed = cleanText.TrimStart();
            if (trimmed.StartsWith(rule.PrefixToRemove, StringComparison.OrdinalIgnoreCase))
                result = trimmed[rule.PrefixToRemove.Length..];
        }

        return ApplyWordCount(result.Trim(), rule.WordCount);
    }

    private static string ExtractWordSlice(string text, TextExtractionRule rule)
    {
        var cleanText = StripHtml(text);
        var words = cleanText.Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries);
        var skip = Math.Max(0, rule.SkipWords);
        if (skip >= words.Length)
            return string.Empty;

        var count = rule.WordCount > 0 ? Math.Min(rule.WordCount, words.Length - skip) : words.Length - skip;
        return string.Join(" ", words.Skip(skip).Take(count));
    }

    private static string ExtractRegex(string text, TextExtractionRule rule)
    {
        if (string.IsNullOrWhiteSpace(rule.RegexPattern))
            return StripHtml(text);

        var match = Regex.Match(text, rule.RegexPattern, RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(500));
        if (!match.Success)
            return string.Empty;

        string val;
        if (match.Groups["val"].Success)
            val = match.Groups["val"].Value;
        else if (match.Groups["value"].Success)
            val = match.Groups["value"].Value;
        else if (match.Groups.Count > 1 && match.Groups[1].Success)
            val = match.Groups[1].Value;
        else
            val = match.Value;

        return StripHtml(val);
    }

    private static string ApplyWordCount(string text, int maxWords)
    {
        if (maxWords <= 0)
            return text;

        var words = text.Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(" ", words.Take(maxWords));
    }
}
