using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Shapes = System.Windows.Shapes;

namespace LabelDesk.Services;

public static class HelpMarkdownRenderer
{
    public static FlowDocument CreateThemedDocument(string text)
    {
        var doc = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI Variable, Segoe UI"),
            FontSize = 14,
            PagePadding = new Thickness(14),
            LineHeight = 22
        };
        ApplyTheme(doc);
        var paragraph = new Paragraph(new Run(text))
        {
            Margin = new Thickness(0, 0, 0, 10)
        };
        doc.Blocks.Add(paragraph);
        return doc;
    }

    public static FlowDocument MarkdownToFlowDocument(string markdown, bool changelogTimeline = false)
    {
        var doc = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI Variable, Segoe UI"),
            FontSize = 13.5,
            PagePadding = new Thickness(16),
            LineHeight = 22
        };
        ApplyTheme(doc);

        var lines = markdown.Replace("\r\n", "\n").Split('\n');
        List? currentList = null;
        var inCodeBlock = false;
        var codeBuilder = new StringBuilder();

        Section? changelogSection = null;
        Grid? changelogGrid = null;
        var changelogRowIndex = 0;

        foreach (var rawLine in lines)
        {
            var line = rawLine;

            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                if (inCodeBlock)
                {
                    inCodeBlock = false;
                    var codeText = codeBuilder.ToString().TrimEnd();
                    codeBuilder.Clear();
                    var codeBlock = CreateCodeBlock(codeText);
                    if (changelogSection is not null && changelogGrid is not null)
                    {
                        AddChangelogContentBlock(changelogGrid, changelogRowIndex, codeBlock);
                        changelogRowIndex++;
                    }
                    else
                    {
                        doc.Blocks.Add(codeBlock);
                    }
                }
                else
                {
                    FlushList(doc, ref currentList);
                    inCodeBlock = true;
                }
                continue;
            }

            if (inCodeBlock)
            {
                codeBuilder.AppendLine(line);
                continue;
            }

            var trimmed = line.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                FlushList(doc, ref currentList);
                continue;
            }

            if (trimmed.StartsWith("### ", StringComparison.Ordinal))
            {
                FlushList(doc, ref currentList);
                var heading = CreateHeading(trimmed[4..].Trim(), 14, FontWeights.SemiBold, new Thickness(0, 12, 0, 4));
                if (changelogSection is not null && changelogGrid is not null)
                {
                    AddChangelogContentBlock(changelogGrid, changelogRowIndex, heading);
                    changelogRowIndex++;
                }
                else
                {
                    doc.Blocks.Add(heading);
                }
                continue;
            }

            if (trimmed.StartsWith("## ", StringComparison.Ordinal))
            {
                FlushList(doc, ref currentList);
                var headingText = trimmed[3..].Trim();

                if (changelogTimeline)
                {
                    if (changelogSection is null)
                    {
                        changelogSection = new Section();
                        doc.Blocks.Add(changelogSection);
                    }

                    var releaseContainer = CreateChangelogReleaseBlock(headingText, out changelogGrid, out changelogRowIndex);
                    changelogSection.Blocks.Add(releaseContainer);
                }
                else
                {
                    doc.Blocks.Add(CreateHeading(headingText, 16, FontWeights.Bold, new Thickness(0, 16, 0, 6)));
                }
                continue;
            }

            if (trimmed.StartsWith("# ", StringComparison.Ordinal))
            {
                FlushList(doc, ref currentList);
                doc.Blocks.Add(CreateHeading(trimmed[2..].Trim(), 18, FontWeights.Bold, new Thickness(0, 0, 0, 10)));
                continue;
            }

            if (trimmed.StartsWith("- ", StringComparison.Ordinal) || trimmed.StartsWith("* ", StringComparison.Ordinal))
            {
                var itemText = trimmed[2..].Trim();
                if (currentList is null)
                {
                    currentList = new List
                    {
                        MarkerStyle = TextMarkerStyle.Disc,
                        Margin = new Thickness(0, 2, 0, 6),
                        Padding = new Thickness(16, 0, 0, 0)
                    };

                    if (changelogSection is not null && changelogGrid is not null)
                    {
                        AddChangelogContentBlock(changelogGrid, changelogRowIndex, currentList);
                        changelogRowIndex++;
                    }
                    else
                    {
                        doc.Blocks.Add(currentList);
                    }
                }

                var listItem = new ListItem();
                var p = new Paragraph { Margin = new Thickness(0, 1, 0, 1) };
                if (changelogTimeline && TryExtractPrefix(itemText, out var prefix, out var remainder))
                {
                    var prefixRun = new Run(prefix + " ")
                    {
                        FontWeight = FontWeights.Bold
                    };
                    prefixRun.SetResourceReference(TextElement.ForegroundProperty, "AccentBrush");
                    p.Inlines.Add(prefixRun);
                    AppendFormattedInlines(p.Inlines, remainder);
                }
                else
                {
                    AppendFormattedInlines(p.Inlines, itemText);
                }
                listItem.Blocks.Add(p);
                currentList.ListItems.Add(listItem);
                continue;
            }

            FlushList(doc, ref currentList);

            var para = new Paragraph { Margin = new Thickness(0, 0, 0, 6) };
            if (changelogTimeline && TryExtractPrefix(trimmed, out var paraPrefix, out var paraRemainder))
            {
                var prefixRun = new Run(paraPrefix + " ")
                {
                    FontWeight = FontWeights.Bold
                };
                prefixRun.SetResourceReference(TextElement.ForegroundProperty, "AccentBrush");
                para.Inlines.Add(prefixRun);
                AppendFormattedInlines(para.Inlines, paraRemainder);
            }
            else
            {
                AppendFormattedInlines(para.Inlines, trimmed);
            }

            if (changelogSection is not null && changelogGrid is not null)
            {
                AddChangelogContentBlock(changelogGrid, changelogRowIndex, para);
                changelogRowIndex++;
            }
            else
            {
                doc.Blocks.Add(para);
            }
        }

        FlushList(doc, ref currentList);
        return doc;
    }

    private static BlockUIContainer CreateChangelogReleaseBlock(string headingText, out Grid contentGrid, out int startRowIndex)
    {
        var parts = headingText.Split('-', 2);
        var version = parts[0].Trim();
        var date = parts.Length > 1 ? parts[1].Trim() : string.Empty;

        var container = new Grid
        {
            Margin = new Thickness(0, 0, 0, 18)
        };

        container.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
        container.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
        container.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var datePanel = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 2, 10, 0)
        };

        var verText = new TextBlock
        {
            Text = version,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        verText.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
        datePanel.Children.Add(verText);

        if (!string.IsNullOrWhiteSpace(date))
        {
            var dateText = new TextBlock
            {
                Text = date,
                FontSize = 11,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 2, 0, 0)
            };
            dateText.SetResourceReference(TextBlock.ForegroundProperty, "SecondaryText");
            datePanel.Children.Add(dateText);
        }

        Grid.SetColumn(datePanel, 0);
        container.Children.Add(datePanel);

        var timelineTrack = new Grid
        {
            HorizontalAlignment = HorizontalAlignment.Center
        };

        var line = new Shapes.Rectangle
        {
            Width = 2,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 10, 0, 0)
        };
        line.SetResourceReference(Shapes.Shape.FillProperty, "BorderBrush");
        timelineTrack.Children.Add(line);

        var dot = new Shapes.Ellipse
        {
            Width = 10,
            Height = 10,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 4, 0, 0)
        };
        dot.SetResourceReference(Shapes.Shape.FillProperty, "AccentBrush");
        timelineTrack.Children.Add(dot);

        Grid.SetColumn(timelineTrack, 1);
        container.Children.Add(timelineTrack);

        var cardBorder = new Border
        {
            CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(14, 10, 14, 10),
            Margin = new Thickness(6, 0, 0, 0)
        };
        cardBorder.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
        cardBorder.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");

        contentGrid = new Grid();
        cardBorder.Child = contentGrid;

        Grid.SetColumn(cardBorder, 2);
        container.Children.Add(cardBorder);

        startRowIndex = 0;
        return new BlockUIContainer(container) { Margin = new Thickness(0) };
    }

    private static void AddChangelogContentBlock(Grid grid, int rowIndex, Block block)
    {
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var doc = new FlowDocument(block)
        {
            PagePadding = new Thickness(0),
            FontSize = 13,
            LineHeight = 20
        };
        ApplyTheme(doc);

        var viewer = new FlowDocumentScrollViewer
        {
            Document = doc,
            IsToolBarVisible = false,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Margin = new Thickness(0, 0, 0, 4)
        };

        Grid.SetRow(viewer, rowIndex);
        grid.Children.Add(viewer);
    }

    private static void FlushList(FlowDocument doc, ref List? list)
    {
        list = null;
    }

    private static Paragraph CreateHeading(string text, double size, FontWeight weight, Thickness margin)
    {
        var p = new Paragraph
        {
            FontSize = size,
            FontWeight = weight,
            Margin = margin
        };
        p.SetResourceReference(TextElement.ForegroundProperty, "PrimaryText");
        AppendFormattedInlines(p.Inlines, text);
        return p;
    }

    private static BlockUIContainer CreateCodeBlock(string code)
    {
        var border = new Border
        {
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(10, 8, 10, 8),
            Margin = new Thickness(0, 4, 0, 8)
        };
        border.SetResourceReference(Border.BackgroundProperty, "SidebarBrush");
        border.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
        border.BorderThickness = new Thickness(1);

        var tb = new TextBlock
        {
            Text = code,
            FontFamily = new FontFamily("Consolas, Courier New, monospace"),
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap
        };
        tb.SetResourceReference(TextBlock.ForegroundProperty, "PrimaryText");
        border.Child = tb;
        return new BlockUIContainer(border);
    }

    private static void AppendFormattedInlines(InlineCollection inlines, string text)
    {
        var pos = 0;
        var len = text.Length;

        while (pos < len)
        {
            var nextSpecial = FindNextFormattingToken(text, pos);
            if (nextSpecial < 0)
            {
                inlines.Add(CreateThemedRun(text[pos..]));
                break;
            }

            if (nextSpecial > pos)
            {
                inlines.Add(CreateThemedRun(text[pos..nextSpecial]));
                pos = nextSpecial;
            }

            if (pos + 1 < len && text[pos] == '*' && text[pos + 1] == '*')
            {
                var end = text.IndexOf("**", pos + 2, StringComparison.Ordinal);
                if (end > pos + 1)
                {
                    var inner = text[(pos + 2)..end];
                    var boldRun = CreateThemedRun(inner);
                    boldRun.FontWeight = FontWeights.Bold;
                    inlines.Add(boldRun);
                    pos = end + 2;
                    continue;
                }
            }

            if (text[pos] == '`')
            {
                var end = text.IndexOf('`', pos + 1);
                if (end > pos)
                {
                    var codeText = text[(pos + 1)..end];
                    var codeRun = new Run(codeText)
                    {
                        FontFamily = new FontFamily("Consolas, Courier New, monospace"),
                        FontSize = 12
                    };
                    codeRun.SetResourceReference(TextElement.ForegroundProperty, "PrimaryText");
                    codeRun.SetResourceReference(TextElement.BackgroundProperty, "SidebarBrush");
                    inlines.Add(codeRun);
                    pos = end + 1;
                    continue;
                }
            }

            if (text[pos] == '*' && (pos + 1 >= len || text[pos + 1] != '*'))
            {
                var end = text.IndexOf('*', pos + 1);
                if (end > pos && (end + 1 >= len || text[end + 1] != '*'))
                {
                    var inner = text[(pos + 1)..end];
                    var italicRun = CreateThemedRun(inner);
                    italicRun.FontStyle = FontStyles.Italic;
                    inlines.Add(italicRun);
                    pos = end + 1;
                    continue;
                }
            }

            inlines.Add(CreateThemedRun(text[pos].ToString()));
            pos++;
        }
    }

    private static int FindNextFormattingToken(string text, int start)
    {
        var iBold = text.IndexOf("**", start, StringComparison.Ordinal);
        var iCode = text.IndexOf('`', start);
        var iItalic = text.IndexOf('*', start);

        var min = -1;
        void Check(int idx)
        {
            if (idx >= 0 && (min < 0 || idx < min)) min = idx;
        }

        Check(iBold);
        Check(iCode);
        Check(iItalic);
        return min;
    }

    private static Run CreateThemedRun(string text)
    {
        var run = new Run(text);
        run.SetResourceReference(TextElement.ForegroundProperty, "PrimaryText");
        return run;
    }

    private static bool TryExtractPrefix(string text, out string prefix, out string remainder)
    {
        prefix = string.Empty;
        remainder = text;

        if (string.IsNullOrWhiteSpace(text))
            return false;

        var colonIndex = text.IndexOf(':');
        if (colonIndex <= 0 || colonIndex > 35)
            return false;

        if (colonIndex + 1 >= text.Length || text[colonIndex + 1] != ' ')
            return false;

        var candidate = text[..colonIndex].Trim();
        if (candidate.Length < 2)
            return false;

        if (candidate.Any(c => c is '.' or ',' or ';' or '!' or '?' or '(' or ')' or '[' or ']' or '`' or '*' or '<' or '>'))
            return false;

        prefix = text[..(colonIndex + 1)].Trim();
        remainder = text[(colonIndex + 1)..].TrimStart();
        return true;
    }

    private static void ApplyTheme(FlowDocument doc)
    {
        doc.SetResourceReference(FlowDocument.BackgroundProperty, "SurfaceBrush");
        doc.SetResourceReference(FlowDocument.ForegroundProperty, "PrimaryText");
    }
}
