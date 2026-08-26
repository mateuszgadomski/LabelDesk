using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace LabelDesk.Controls;

public static class FormattedTextHelper
{
    private static readonly Regex MarkdownRegex = new(
        @"(\*\*(.+?)\*\*)|(__([^_]+)__)|(\*([^\*]+)\*)|(`([^`]+)`)",
        RegexOptions.Compiled);

    public static readonly DependencyProperty MarkdownProperty =
        DependencyProperty.RegisterAttached(
            "Markdown",
            typeof(string),
            typeof(FormattedTextHelper),
            new PropertyMetadata(string.Empty, OnMarkdownChanged));

    public static string GetMarkdown(DependencyObject obj) => (string)obj.GetValue(MarkdownProperty);
    public static void SetMarkdown(DependencyObject obj, string value) => obj.SetValue(MarkdownProperty, value);

    private static void OnMarkdownChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBlock textBlock)
            return;

        var text = e.NewValue as string;
        textBlock.Inlines.Clear();
        if (string.IsNullOrEmpty(text))
            return;

        var lastIndex = 0;
        foreach (Match match in MarkdownRegex.Matches(text))
        {
            if (match.Index > lastIndex)
            {
                var plain = text.Substring(lastIndex, match.Index - lastIndex);
                textBlock.Inlines.Add(new Run(plain));
            }

            if (match.Groups[1].Success) // **bold**
            {
                textBlock.Inlines.Add(new Run(match.Groups[2].Value) { FontWeight = FontWeights.SemiBold });
            }
            else if (match.Groups[3].Success) // __underline__
            {
                var span = new Span(new Run(match.Groups[4].Value));
                span.TextDecorations.Add(TextDecorations.Underline);
                textBlock.Inlines.Add(span);
            }
            else if (match.Groups[5].Success) // *italic*
            {
                textBlock.Inlines.Add(new Run(match.Groups[6].Value) { FontStyle = FontStyles.Italic });
            }
            else if (match.Groups[7].Success) // `code`
            {
                textBlock.Inlines.Add(new Run(match.Groups[8].Value)
                {
                    FontWeight = FontWeights.SemiBold
                });
            }

            lastIndex = match.Index + match.Length;
        }

        if (lastIndex < text.Length)
        {
            textBlock.Inlines.Add(new Run(text.Substring(lastIndex)));
        }
    }
}

