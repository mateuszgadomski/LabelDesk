using LabelDesk.Models;

namespace LabelDesk.ViewModels;

public sealed record AlignmentOption(LabelTextAlignment Alignment, string DisplayName)
{
    public override string ToString() => DisplayName;
}

public sealed record VerticalAlignmentOption(LabelVerticalAlignment Alignment, string DisplayName)
{
    public override string ToString() => DisplayName;
}

public sealed record JustifyOption(RowJustify Justify, string DisplayName)
{
    public override string ToString() => DisplayName;
}

public sealed record PreviewProductOption(Product? Product, string DisplayName)
{
    public override string ToString() => DisplayName;
}

public sealed record PreviewSortOption(string Id, string DisplayName)
{
    public override string ToString() => DisplayName;
}
