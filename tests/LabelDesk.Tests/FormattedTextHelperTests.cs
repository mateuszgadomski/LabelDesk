using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using FluentAssertions;
using LabelDesk.Controls;

namespace LabelDesk.Tests;

public class FormattedTextHelperTests
{
    [Fact]
    public void MarkdownProperty_parses_bold_text_correctly()
    {
        RunOnStaThread(() =>
        {
            var textBlock = new TextBlock();
            FormattedTextHelper.SetMarkdown(textBlock, "Hello **bold world** end");

            textBlock.Inlines.Should().HaveCount(3);

            var first = textBlock.Inlines.ElementAt(0) as Run;
            first.Should().NotBeNull();
            first!.Text.Should().Be("Hello ");
            first.FontWeight.Should().Be(FontWeights.Normal);

            var second = textBlock.Inlines.ElementAt(1) as Run;
            second.Should().NotBeNull();
            second!.Text.Should().Be("bold world");
            second.FontWeight.Should().Be(FontWeights.SemiBold);

            var third = textBlock.Inlines.ElementAt(2) as Run;
            third.Should().NotBeNull();
            third!.Text.Should().Be(" end");
        });
    }

    [Fact]
    public void Services_FormattedTextHelper_StripMarkdown_removes_delimiters()
    {
        var stripped = LabelDesk.Services.FormattedTextHelper.StripMarkdown("Skład: **Herbata czarna**, *bergamotka*, __alergeny__");
        stripped.Should().Be("Skład: Herbata czarna, bergamotka, alergeny");
    }

    [Fact]
    public void Services_FormattedTextHelper_ParseSpans_identifies_styles()
    {
        var spans = LabelDesk.Services.FormattedTextHelper.ParseSpans("Hello **bold** and *italic* and __under__");
        spans.Should().ContainSingle(s => s.Text == "bold" && s.Bold);
        spans.Should().ContainSingle(s => s.Text == "italic" && s.Italic);
        spans.Should().ContainSingle(s => s.Text == "under" && s.Underline);
    }

    private static void RunOnStaThread(Action action)
    {
        Exception? exception = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                exception = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (exception is not null)
            throw exception;
    }
}
