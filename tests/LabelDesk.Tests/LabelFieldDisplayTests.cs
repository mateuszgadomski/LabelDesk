using FluentAssertions;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.Tests;

public class LabelFieldDisplayTests
{
    [Fact]
    public void FormatText_skips_duplicate_prefix_for_colon_and_dash_separators()
    {
        var element = new LayoutElement
        {
            Kind = LayoutElementKind.Text,
            ShowPrefix = true
        };

        LabelFieldDisplay.FormatText(element, "Composition: Black tea", "Composition")
            .Should().Be("Composition: Black tea");
        LabelFieldDisplay.FormatText(element, "Composition： Black tea", "Composition")
            .Should().Be("Composition： Black tea");
        LabelFieldDisplay.FormatText(element, "Composition - Black tea", "Composition")
            .Should().Be("Composition - Black tea");
    }

    [Fact]
    public void FormatText_skips_duplicate_prefix_when_value_is_only_prefix()
    {
        var element = new LayoutElement
        {
            Kind = LayoutElementKind.Text,
            ShowPrefix = true
        };

        LabelFieldDisplay.FormatText(element, "Composition", "Composition")
            .Should().Be("Composition");
    }

    [Fact]
    public void FormatText_normalizes_display_name_trailing_separator()
    {
        var element = new LayoutElement
        {
            Kind = LayoutElementKind.Text,
            ShowPrefix = true
        };

        LabelFieldDisplay.FormatText(element, "Black tea", "Composition:")
            .Should().Be("Composition: Black tea");
    }

    [Fact]
    public void FormatText_places_value_on_new_line_when_enabled()
    {
        var element = new LayoutElement
        {
            Kind = LayoutElementKind.Text,
            ShowPrefix = true,
            PrefixOnNewLine = true
        };

        LabelFieldDisplay.FormatText(element, "Black tea", "Composition")
            .Should().Be($"Composition:{Environment.NewLine}Black tea");
    }

    [Fact]
    public void BuildTextParts_exposes_prefix_style_flags()
    {
        var element = new LayoutElement
        {
            Kind = LayoutElementKind.Text,
            ShowPrefix = true,
            FontBold = false,
            PrefixBold = true
        };

        var parts = LabelFieldDisplay.BuildTextParts(element, "Black tea", "Composition");

        parts.HasGeneratedPrefix.Should().BeTrue();
        parts.PrefixBold.Should().BeTrue();
        parts.PrefixText.Should().Be("Composition: ");
        parts.ValueText.Should().Be("Black tea");
    }

    [Fact]
    public void FormatText_can_disable_colon_separator_for_prefix()
    {
        var element = new LayoutElement
        {
            Kind = LayoutElementKind.Text,
            ShowPrefix = true,
            PrefixUseColon = false
        };

        LabelFieldDisplay.FormatText(element, "Black tea", "Composition")
            .Should().Be("Composition Black tea");
    }

    [Fact]
    public void FormatText_skips_duplicate_prefix_for_whitespace_separator()
    {
        var element = new LayoutElement
        {
            Kind = LayoutElementKind.Text,
            ShowPrefix = true,
            PrefixUseColon = false
        };

        LabelFieldDisplay.FormatText(element, "Composition Black tea", "Composition")
            .Should().Be("Composition Black tea");
    }
}
