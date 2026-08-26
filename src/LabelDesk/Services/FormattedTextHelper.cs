using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;

namespace LabelDesk.Services;

public sealed record StyledTextSpan(string Text, bool Bold, bool Italic, bool Underline);

public static class FormattedTextHelper
{
    private static readonly Regex MarkdownTokensRegex = new(
        @"(\*\*(.+?)\*\*)|(__([^_]+)__)|(\*([^\*]+)\*)|(`([^`]+)`)",
        RegexOptions.Compiled);

    public static string StripMarkdown(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        return MarkdownTokensRegex.Replace(text, m =>
        {
            if (m.Groups[2].Success) return m.Groups[2].Value; // **bold**
            if (m.Groups[4].Success) return m.Groups[4].Value; // __underline__
            if (m.Groups[6].Success) return m.Groups[6].Value; // *italic*
            if (m.Groups[8].Success) return m.Groups[8].Value; // `code`
            return m.Value;
        });
    }

    public static List<StyledTextSpan> ParseSpans(
        string text,
        bool baseBold = false,
        bool baseItalic = false,
        bool baseUnderline = false)
    {
        var result = new List<StyledTextSpan>();
        if (string.IsNullOrEmpty(text))
            return result;

        var lines = text.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
        for (var l = 0; l < lines.Length; l++)
        {
            if (l > 0)
                result.Add(new StyledTextSpan(Environment.NewLine, baseBold, baseItalic, baseUnderline));

            var line = lines[l];
            ParseLineSpans(result, line, baseBold, baseItalic, baseUnderline);
        }

        return result;
    }

    public static void PopulateInlines(
        InlineCollection inlines,
        string text,
        bool baseBold = false,
        bool baseItalic = false,
        bool baseUnderline = false)
    {
        if (string.IsNullOrEmpty(text))
            return;

        var spans = ParseSpans(text, baseBold, baseItalic, baseUnderline);
        foreach (var span in spans)
        {
            if (span.Text == Environment.NewLine)
            {
                inlines.Add(new LineBreak());
                continue;
            }

            var run = new Run(span.Text)
            {
                FontWeight = span.Bold ? FontWeights.Bold : FontWeights.Normal,
                FontStyle = span.Italic ? FontStyles.Italic : FontStyles.Normal,
                TextDecorations = span.Underline ? TextDecorations.Underline : null
            };
            inlines.Add(run);
        }
    }

    private static void ParseLineSpans(
        List<StyledTextSpan> spans,
        string line,
        bool baseBold,
        bool baseItalic,
        bool baseUnderline)
    {
        if (string.IsNullOrEmpty(line))
            return;

        var i = 0;
        while (i < line.Length)
        {
            // Check for **bold**
            if (i + 1 < line.Length && line[i] == '*' && line[i + 1] == '*')
            {
                var end = line.IndexOf("**", i + 2, StringComparison.Ordinal);
                if (end > i + 2)
                {
                    var content = line.Substring(i + 2, end - (i + 2));
                    spans.Add(new StyledTextSpan(content, true, baseItalic, baseUnderline));
                    i = end + 2;
                    continue;
                }
            }

            // Check for __underline__
            if (i + 1 < line.Length && line[i] == '_' && line[i + 1] == '_')
            {
                var end = line.IndexOf("__", i + 2, StringComparison.Ordinal);
                if (end > i + 2)
                {
                    var content = line.Substring(i + 2, end - (i + 2));
                    spans.Add(new StyledTextSpan(content, baseBold, baseItalic, true));
                    i = end + 2;
                    continue;
                }
            }

            // Check for *italic*
            if (line[i] == '*' && (i + 1 == line.Length || line[i + 1] != '*'))
            {
                var end = line.IndexOf('*', i + 1);
                if (end > i + 1)
                {
                    var content = line.Substring(i + 1, end - (i + 1));
                    spans.Add(new StyledTextSpan(content, baseBold, true, baseUnderline));
                    i = end + 1;
                    continue;
                }
            }

            // Regular text segment
            var nextSpecial = line.IndexOfAny(new[] { '*', '_' }, i);
            if (nextSpecial < 0)
            {
                var remaining = line.Substring(i);
                spans.Add(new StyledTextSpan(remaining, baseBold, baseItalic, baseUnderline));
                break;
            }
            else if (nextSpecial > i)
            {
                var plain = line.Substring(i, nextSpecial - i);
                spans.Add(new StyledTextSpan(plain, baseBold, baseItalic, baseUnderline));
                i = nextSpecial;
            }
            else
            {
                spans.Add(new StyledTextSpan(line[i].ToString(), baseBold, baseItalic, baseUnderline));
                i++;
            }
        }
    }
}

