using System.Text.Json;
using FluentAssertions;
using LabelDesk.Models;
using LabelDesk.Services;
using LabelDesk.ViewModels;

namespace LabelDesk.Tests;

public class LayoutVerticalAlignmentPersistenceTests
{
    [Theory]
    [InlineData(LabelVerticalAlignment.Top)]
    [InlineData(LabelVerticalAlignment.Center)]
    [InlineData(LabelVerticalAlignment.Bottom)]
    [InlineData(LabelVerticalAlignment.SpaceBetween)]
    [InlineData(LabelVerticalAlignment.SpaceAround)]
    [InlineData(LabelVerticalAlignment.SpaceEvenly)]
    public void LabelLayout_json_roundtrips_content_vertical_alignment(LabelVerticalAlignment alignment)
    {
        var layout = new LabelLayout
        {
            VerticalAlignment = alignment,
            Rows = [new LayoutRow { HeightPercent = 20, AutoHeight = false }]
        };

        var json = JsonSerializer.Serialize(layout, JsonOptions.Default);
        var loaded = JsonSerializer.Deserialize<LabelLayout>(json, JsonOptions.Default);

        loaded.Should().NotBeNull();
        loaded!.VerticalAlignment.Should().Be(alignment);
    }

    [Fact]
    public void ResolveVerticalAlignmentOption_keeps_SpaceEvenly_when_layout_options_are_used()
    {
        var layoutOptions = new[]
        {
            new VerticalAlignmentOption(LabelVerticalAlignment.Top, "Top"),
            new VerticalAlignmentOption(LabelVerticalAlignment.Center, "Center"),
            new VerticalAlignmentOption(LabelVerticalAlignment.Bottom, "Bottom"),
            new VerticalAlignmentOption(LabelVerticalAlignment.SpaceBetween, "Space between"),
            new VerticalAlignmentOption(LabelVerticalAlignment.SpaceAround, "Space around"),
            new VerticalAlignmentOption(LabelVerticalAlignment.SpaceEvenly, "Space evenly")
        };

        var resolved = LayoutEditorViewModel.ResolveVerticalAlignmentOption(
            LabelVerticalAlignment.SpaceEvenly, layoutOptions);

        resolved.Alignment.Should().Be(LabelVerticalAlignment.SpaceEvenly);
    }

    [Fact]
    public void ResolveVerticalAlignmentOption_falls_back_when_list_only_has_element_modes()
    {
        // Element "Vertical" combo has Top/Center/Bottom only. Using that list for layout
        // content vertical was the bug: SpaceEvenly collapsed to Center on reopen.
        var elementOptions = new[]
        {
            new VerticalAlignmentOption(LabelVerticalAlignment.Top, "Top"),
            new VerticalAlignmentOption(LabelVerticalAlignment.Center, "Center"),
            new VerticalAlignmentOption(LabelVerticalAlignment.Bottom, "Bottom")
        };

        var resolved = LayoutEditorViewModel.ResolveVerticalAlignmentOption(
            LabelVerticalAlignment.SpaceEvenly, elementOptions);

        resolved.Alignment.Should().Be(LabelVerticalAlignment.Center);
    }
}
