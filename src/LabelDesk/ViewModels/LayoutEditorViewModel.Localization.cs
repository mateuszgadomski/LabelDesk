using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.ViewModels;

public partial class LayoutEditorViewModel
{
    public void RefreshLabels()
    {
        PageTitle = _localization.Get("Layout.Title");
        SaveLabel = _localization.Get("Layout.Save");
        ExportPdfLabel = _localization.Get("Layout.ExportPdf");
        AddRowLabel = _localization.Get("Layout.AddRow");
        DeleteRowLabel = _localization.Get("Layout.DeleteRow");
        MoveUpLabel = _localization.Get("Layout.MoveUp");
        MoveDownLabel = _localization.Get("Layout.MoveDown");
        SectionLayoutLabel = _localization.Get("Layout.SectionLayout");
        SectionRowLabel = _localization.Get("Layout.SectionRow");
        SectionElementLabel = _localization.Get("Layout.SectionElement");
        MarginTopLabel = _localization.Get("Layout.MarginTop");
        MarginBottomLabel = _localization.Get("Layout.MarginBottom");
        MarginLeftLabel = _localization.Get("Layout.MarginLeft");
        MarginRightLabel = _localization.Get("Layout.MarginRight");
        HeightPercentLabel = _localization.Get("Layout.HeightPercent");
        WidthPercentLabel = _localization.Get("Layout.WidthPercent");
        GapPercentLabel = _localization.Get("Layout.GapPercent");
        ColumnsLabel = _localization.Get("Layout.Columns");
        RowNameLabel = _localization.Get("Layout.RowName");
        RowAlignmentLabel = _localization.Get("Layout.RowAlignment");
        RowJustifyLabel = _localization.Get("Layout.RowJustify");
        RowAutoHeightLabel = _localization.Get("Layout.RowAutoHeight");
        RowMarginsLabel = _localization.Get("Layout.RowMargins");
        RowDividersSectionLabel = _localization.Get("Layout.RowDividersSection");
        RowDividerTopLabel = _localization.Get("Layout.RowDividerTop");
        RowDividerBottomLabel = _localization.Get("Layout.RowDividerBottom");
        RowDividerWidthLabel = _localization.Get("Layout.RowDividerWidth");
        RowDividerThicknessLabel = _localization.Get("Layout.RowDividerThickness");
        TemplateLayoutNotice = _localization.Get("Layout.TemplateLayoutNotice");
        FieldKeyLabel = _localization.Get("Layout.FieldKey");
        FontSizeLabel = _localization.Get("Layout.FontSize");
        FontFamilyLabel = _localization.Get("Layout.FontFamily");
        FontBoldLabel = _localization.Get("Layout.FontBold");
        FontItalicLabel = _localization.Get("Layout.FontItalic");
        FontUnderlineLabel = _localization.Get("Layout.FontUnderline");
        AlignmentLabel = _localization.Get("Layout.HorizontalAlignment");
        VerticalAlignmentLabel = _localization.Get("Layout.VerticalAlignment");
        LayoutVerticalAlignmentLabel = _localization.Get("Layout.ContentVerticalAlignment");
        ElementWidthPercentLabel = _localization.Get("Layout.ElementWidthPercent");
        RebuildAlignmentOptions();
        RebuildVerticalAlignmentOptions();
        RebuildJustifyOptions();
        BarcodeHriLabel = _localization.Get("Layout.BarcodeHri");
        ShowPrefixLabel = _localization.Get("Layout.ShowPrefix");
        PrefixUseColonLabel = _localization.Get("Layout.PrefixUseColon");
        PrefixOnNewLineLabel = _localization.Get("Layout.PrefixOnNewLine");
        PrefixBoldLabel = _localization.Get("Layout.PrefixBold");
        PrefixItalicLabel = _localization.Get("Layout.PrefixItalic");
        PrefixUnderlineLabel = _localization.Get("Layout.PrefixUnderline");
        PrefixFontSizeLabel = _localization.Get("Layout.PrefixFontSize");
        PrefixFontFamilyLabel = _localization.Get("Layout.PrefixFontFamily");
        PrefixStyleLabel = _localization.Get("Layout.PrefixStyle");
        PrefixPreviewLabel = _localization.Get("Layout.PrefixPreview");
        ElementLabel = _localization.Get("Layout.Element");
        DirtyHint = _localization.Get("Layout.DirtyHint");
        FieldFormattingHint = _localization.Get("Layout.FieldFormattingHint");
        FieldRowHeightHint = _localization.Get("Layout.FieldRowHeightHint");
        RowElementHint = _localization.Get("Layout.RowElementHint");
        RowGapLabel = _localization.Get("Layout.RowGap");
        ColumnGapLabel = _localization.Get("Layout.ColumnGap");
        LayoutNodeLabel = _localization.Get("Layout.LayoutNode");
        RowNodeFormat = _localization.Get("Layout.RowNodeFormat");
        MoveLeftLabel = _localization.Get("Layout.MoveLeft");
        MoveRightLabel = _localization.Get("Layout.MoveRight");
        AddFieldLabel = _localization.Get("Layout.AddField");
        HierarchyTitle = _localization.Get("Layout.HierarchyTitle");
        LayoutGuideTitle = _localization.Get("Layout.GuideTitle");
        LayoutGuideStepOneBadge = _localization.Get("Layout.GuideStepOneBadge");
        LayoutGuideStepOne = _localization.Get("Layout.GuideStepOne");
        LayoutGuideStepTwoBadge = _localization.Get("Layout.GuideStepTwoBadge");
        LayoutGuideStepTwo = _localization.Get("Layout.GuideStepTwo");
        LayoutGuideStepThreeBadge = _localization.Get("Layout.GuideStepThreeBadge");
        LayoutGuideStepThree = _localization.Get("Layout.GuideStepThree");
        EmptyLayoutTitle = _localization.Get("Layout.EmptyLayoutTitle");
        EmptyLayoutBody = _localization.Get("Layout.EmptyLayoutBody");
        EmptyLayoutStructureHint = _localization.Get("Layout.EmptyLayoutStructureHint");
        StructureSelectTip = _localization.Get("Layout.StructureSelectTip");
        MiniTipLabel = _localization.Get("Layout.MiniTipLabel");
        RowSetupTip = _localization.Get("Layout.RowSetupTip");
        PreviewClickTipLabel = _localization.Get("Layout.MiniTipLabel");
        PreviewClickTipBody = _localization.Get("Layout.PreviewClickTipBody");
        OnPropertyChanged(nameof(ShowStructureSelectTip));
        OnPropertyChanged(nameof(ShowLayoutAddRowTip));
        PreviewLabelSizePrefix = _localization.Get("Layout.PreviewLabelSizePrefix");
        PreviewLabelSizeLink = _localization.Get("Layout.PreviewLabelSizeLink");
        PreviewLabelSizeSuffix = _localization.Get("Layout.PreviewLabelSizeSuffix");
        DeleteFieldLabel = _localization.Get("Layout.DeleteField");
        MoveRowUpLabel = _localization.Get("Layout.MoveRowUp");
        MoveRowDownLabel = _localization.Get("Layout.MoveRowDown");
        MoveColumnLeftLabel = _localization.Get("Layout.MoveColumnLeft");
        MoveColumnRightLabel = _localization.Get("Layout.MoveColumnRight");
        PreviewSourceLabel = _localization.Get("Layout.PreviewSourceLabel");
        PreviewSourceSearchLabel = _localization.Get("Layout.PreviewSourceSearchLabel");
        PreviewSourceFilterPlaceholder = _localization.Get("Layout.PreviewSourceFilterPlaceholder");
        PreviewSourceDefaultLabel = _localization.Get("Layout.PreviewSourceDefault");
        PreviewSourceChooseLabel = _localization.Get("Layout.PreviewSourceChoose");
        PreviewSourceCloseLabel = _localization.Get("Layout.PreviewSourceClose");
        PreviewSourceAcceptLabel = _localization.Get("Layout.PreviewSourceAccept");
        PreviewSourceSortLabel = _localization.Get("Layout.PreviewSourceSortLabel");
        PreviewSourceListLabel = _localization.Get("Layout.PreviewSourceListLabel");
        PreviewSourceResultsFormat = _localization.Get("Layout.PreviewSourceResultsFormat");
        PreviewSourcePrevPageLabel = _localization.Get("Layout.PreviewSourcePrevPageLabel");
        PreviewSourceNextPageLabel = _localization.Get("Layout.PreviewSourceNextPageLabel");
        PreviewSourcePageFormat = _localization.Get("Layout.PreviewSourcePageFormat");
        RebuildPreviewSortOptions();
        RebuildPreviewSources();
        UpdateCanvasSize();
        RefreshPreview();
    }

    private void RebuildAlignmentOptions()
    {
        var current = EditAlignment?.Alignment ?? LabelTextAlignment.Center;
        var currentRow = EditRowAlignment?.Alignment ?? LabelTextAlignment.Center;
        AlignmentOptions.Clear();
        AlignmentOptions.Add(new AlignmentOption(LabelTextAlignment.Left, _localization.Get("Layout.AlignLeft")));
        AlignmentOptions.Add(new AlignmentOption(LabelTextAlignment.Center, _localization.Get("Layout.AlignCenter")));
        AlignmentOptions.Add(new AlignmentOption(LabelTextAlignment.Right, _localization.Get("Layout.AlignRight")));
        EditAlignment = FindAlignmentOption(current);
        EditRowAlignment = FindAlignmentOption(currentRow);
    }

    private AlignmentOption FindAlignmentOption(LabelTextAlignment alignment) =>
        AlignmentOptions.FirstOrDefault(o => o.Alignment == alignment)
        ?? AlignmentOptions.FirstOrDefault(o => o.Alignment == LabelTextAlignment.Center)
        ?? AlignmentOptions[0];

    private void RebuildVerticalAlignmentOptions()
    {
        var current = EditVerticalAlignment?.Alignment ?? LabelVerticalAlignment.Center;
        var currentLayout = EditLayoutVerticalAlignment?.Alignment ?? LabelVerticalAlignment.Center;
        VerticalAlignmentOptions.Clear();
        VerticalAlignmentOptions.Add(
            new VerticalAlignmentOption(LabelVerticalAlignment.Top, _localization.Get("Layout.AlignTop")));
        VerticalAlignmentOptions.Add(
            new VerticalAlignmentOption(LabelVerticalAlignment.Center, _localization.Get("Layout.AlignMiddle")));
        VerticalAlignmentOptions.Add(
            new VerticalAlignmentOption(LabelVerticalAlignment.Bottom, _localization.Get("Layout.AlignBottom")));

        LayoutVerticalAlignmentOptions.Clear();
        LayoutVerticalAlignmentOptions.Add(
            new VerticalAlignmentOption(LabelVerticalAlignment.Top, _localization.Get("Layout.AlignTop")));
        LayoutVerticalAlignmentOptions.Add(
            new VerticalAlignmentOption(LabelVerticalAlignment.Center, _localization.Get("Layout.AlignMiddle")));
        LayoutVerticalAlignmentOptions.Add(
            new VerticalAlignmentOption(LabelVerticalAlignment.Bottom, _localization.Get("Layout.AlignBottom")));
        LayoutVerticalAlignmentOptions.Add(
            new VerticalAlignmentOption(LabelVerticalAlignment.SpaceBetween, _localization.Get("Layout.JustifySpaceBetween")));
        LayoutVerticalAlignmentOptions.Add(
            new VerticalAlignmentOption(LabelVerticalAlignment.SpaceAround, _localization.Get("Layout.JustifySpaceAround")));
        LayoutVerticalAlignmentOptions.Add(
            new VerticalAlignmentOption(LabelVerticalAlignment.SpaceEvenly, _localization.Get("Layout.JustifySpaceEvenly")));

        EditVerticalAlignment = FindVerticalAlignmentOption(current);
        EditLayoutVerticalAlignment = FindLayoutVerticalAlignmentOption(currentLayout);
    }

    private VerticalAlignmentOption FindVerticalAlignmentOption(LabelVerticalAlignment alignment) =>
        ResolveVerticalAlignmentOption(alignment, VerticalAlignmentOptions);

    private VerticalAlignmentOption FindLayoutVerticalAlignmentOption(LabelVerticalAlignment alignment) =>
        ResolveVerticalAlignmentOption(alignment, LayoutVerticalAlignmentOptions);

    /// <summary>
    /// Picks a matching option from the given list (layout list includes Space*).
    /// Must use <see cref="LayoutVerticalAlignmentOptions"/> when restoring layout content vertical.
    /// </summary>
    internal static VerticalAlignmentOption ResolveVerticalAlignmentOption(
        LabelVerticalAlignment alignment,
        IEnumerable<VerticalAlignmentOption> options)
    {
        var list = options as IList<VerticalAlignmentOption> ?? options.ToList();
        if (list.Count == 0)
            return new VerticalAlignmentOption(LabelVerticalAlignment.Center, nameof(LabelVerticalAlignment.Center));

        return list.FirstOrDefault(o => o.Alignment == alignment)
               ?? list.FirstOrDefault(o => o.Alignment == LabelVerticalAlignment.Center)
               ?? list[0];
    }

    private void RebuildJustifyOptions()
    {
        var current = EditRowJustify?.Justify ?? RowJustify.Fill;
        JustifyOptions.Clear();
        JustifyOptions.Add(new JustifyOption(RowJustify.Fill, _localization.Get("Layout.JustifyFill")));
        JustifyOptions.Add(new JustifyOption(RowJustify.Start, _localization.Get("Layout.JustifyStart")));
        JustifyOptions.Add(new JustifyOption(RowJustify.Center, _localization.Get("Layout.JustifyCenter")));
        JustifyOptions.Add(new JustifyOption(RowJustify.End, _localization.Get("Layout.JustifyEnd")));
        JustifyOptions.Add(new JustifyOption(RowJustify.SpaceBetween, _localization.Get("Layout.JustifySpaceBetween")));
        JustifyOptions.Add(new JustifyOption(RowJustify.SpaceAround, _localization.Get("Layout.JustifySpaceAround")));
        JustifyOptions.Add(new JustifyOption(RowJustify.SpaceEvenly, _localization.Get("Layout.JustifySpaceEvenly")));
        EditRowJustify = FindJustifyOption(current);
        OnPropertyChanged(nameof(ShowRowGapEdit));
    }

    private JustifyOption FindJustifyOption(RowJustify justify) =>
        JustifyOptions.FirstOrDefault(o => o.Justify == justify)
        ?? JustifyOptions[0];
}
