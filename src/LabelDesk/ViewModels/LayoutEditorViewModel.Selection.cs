using LabelDesk.Models;
using LabelDesk.Services;
using CommunityToolkit.Mvvm.Input;

namespace LabelDesk.ViewModels;

public partial class LayoutEditorViewModel
{
    partial void OnSelectedPreviewSourceChanged(PreviewProductOption? value)
    {
        if (_suppressPreviewSourceSync)
            return;

        RebuildSampleValues();
        OnPropertyChanged(nameof(PrefixPreviewText));
        RefreshPreview();
    }

    partial void OnPreviewSourceFilterChanged(string value)
    {
        if (_suppressPreviewSourceSync)
            return;

        PreviewSourcePage = 1;
        RebuildPreviewSources();
    }

    partial void OnPreviewSourceMatchedCountChanged(int value) =>
        OnPropertyChanged(nameof(PreviewSourceResultsText));

    partial void OnPreviewSourceResultsFormatChanged(string value) =>
        OnPropertyChanged(nameof(PreviewSourceResultsText));

    partial void OnSelectedPreviewSortChanged(PreviewSortOption? value)
    {
        if (_suppressPreviewSourceSync)
            return;

        PreviewSourcePage = 1;
        RebuildPreviewSources();
    }

    public string FormatRowTitle(int index)
    {
        if (index < 0 || index >= Rows.Count)
            return string.Format(System.Globalization.CultureInfo.CurrentCulture, RowNodeFormat, index + 1);

        var name = Rows[index].Name;
        return string.IsNullOrWhiteSpace(name)
            ? string.Format(System.Globalization.CultureInfo.CurrentCulture, RowNodeFormat, index + 1)
            : name.Trim();
    }

    partial void OnSelectionScopeChanged(LayoutSelectionScope value)
    {
        OnPropertyChanged(nameof(IsLayoutScope));
        OnPropertyChanged(nameof(IsRowScope));
        OnPropertyChanged(nameof(IsElementScope));
        OnPropertyChanged(nameof(ShowPreviewTip));
        OnPropertyChanged(nameof(ShowRowSetupTip));
        OnPropertyChanged(nameof(ShowEmptyLayoutState));
        OnPropertyChanged(nameof(ShowStructureSelectTip));
        OnPropertyChanged(nameof(ShowLayoutAddRowTip));
        OnPropertyChanged(nameof(IsTextElementSelected));
        OnPropertyChanged(nameof(IsBarcodeSelected));
        OnPropertyChanged(nameof(ShowAdvancedPrefixOptions));
        OnPropertyChanged(nameof(PrefixPreviewText));
        NotifyMoveChrome();
        RefreshPreview();
    }

    partial void OnSelectedTypeChanged(ProductType? value)
    {
        IsPreviewSourcePickerOpen = false;
        OnPropertyChanged(nameof(ShowPreviewTip));
        OnPropertyChanged(nameof(ShowRowSetupTip));
        OnPropertyChanged(nameof(ShowEmptyLayoutState));
        OnPropertyChanged(nameof(ShowStructureSelectTip));
        OnPropertyChanged(nameof(ShowLayoutAddRowTip));
        RebuildFieldKeys();
        RebuildPreviewSources();
        RebuildSampleValues();
        SaveCommand.NotifyCanExecuteChanged();
        if (!_suppressTypeLoad)
            _ = LoadLayoutAsync();
    }

    partial void OnSelectedRowChanged(LayoutRow? value)
    {
        SyncEditFromSelection();
        RebuildAddableFieldKeys();
        OnPropertyChanged(nameof(HasSelectedRow));
        NotifyMoveChrome();
        if (value is not null)
        {
            if (SelectionScope == LayoutSelectionScope.Layout)
                SelectionScope = LayoutSelectionScope.Row;
            if (SelectedElement is null || !value.Columns.Contains(SelectedElement))
                SelectedElement = value.Columns.FirstOrDefault();
        }

        RefreshPreview();
    }

    partial void OnSelectedElementChanged(LayoutElement? value)
    {
        if (value is not null)
        {
            var owner = Rows.FirstOrDefault(r => r.Columns.Contains(value));
            if (owner is not null && !ReferenceEquals(SelectedRow, owner))
                SelectedRow = owner;
            if (SelectionScope != LayoutSelectionScope.Element)
                SelectionScope = LayoutSelectionScope.Element;
        }

        SyncEditFromSelection();
        RebuildAddableFieldKeys();
        OnPropertyChanged(nameof(HasSelectedElement));
        OnPropertyChanged(nameof(IsBarcodeSelected));
        OnPropertyChanged(nameof(IsTextElementSelected));
        OnPropertyChanged(nameof(ShowAdvancedPrefixOptions));
        OnPropertyChanged(nameof(PrefixPreviewText));
        NotifyMoveChrome();
        RefreshPreview();
    }

    partial void OnIsCreateSessionChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowPreviewDataPanel));
        if (value)
            IsPreviewSourcePickerOpen = false;
    }

    partial void OnIsPreviewOnlyChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowEditorChrome));
        OnPropertyChanged(nameof(ShowInspectorSave));
        OnPropertyChanged(nameof(ShowInspectorDirtyHint));
        OnPropertyChanged(nameof(ShowPreviewTip));
        OnPropertyChanged(nameof(ShowRowSetupTip));
        OnPropertyChanged(nameof(ShowEmptyLayoutState));
        OnPropertyChanged(nameof(ShowStructureSelectTip));
        OnPropertyChanged(nameof(ShowLayoutAddRowTip));
        OnPropertyChanged(nameof(ShowPreviewDataPanel));
        NotifyMoveChrome();
        UpdateCanvasSize();
        RefreshPreview();
    }

    partial void OnShowInlineSaveChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowInspectorSave));
        OnPropertyChanged(nameof(ShowInspectorDirtyHint));
    }

    partial void OnIsDirtyChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowInspectorDirtyHint));
        SaveCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void SelectLayoutScope()
    {
        SelectionScope = LayoutSelectionScope.Layout;
        SelectedElement = null;
        SelectedRow = null;
        RefreshPreview();
    }

    [RelayCommand]
    private void SelectRowScope(LayoutRow? row)
    {
        if (row is null)
            return;
        SelectedRow = row;
        SelectedElement = row.Columns.FirstOrDefault();
        SelectionScope = LayoutSelectionScope.Row;
    }

    [RelayCommand]
    private void SelectElementScope(LayoutElement? element)
    {
        if (element is null)
            return;
        SelectedElement = element;
        SelectionScope = LayoutSelectionScope.Element;
    }

    public void SelectSlot(LayoutRow row, LayoutElement element)
    {
        if (!row.Columns.Contains(element))
            return;
        SelectedRow = row;
        SelectedElement = element;
        SelectionScope = LayoutSelectionScope.Element;
    }

    private void SyncEditFromSelection()
    {
        _suppressEditSync = true;
        if (SelectedRow is not null)
        {
            SelectedRow.NormalizeMargins();
            EditRowAutoHeight = SelectedRow.AutoHeight;
            EditRowMarginTop = SelectedRow.ClampedMarginTopPercent;
            EditRowMarginBottom = SelectedRow.ClampedMarginBottomPercent;
            EditRowMarginLeft = SelectedRow.ClampedMarginLeftPercent;
            EditRowMarginRight = SelectedRow.ClampedMarginRightPercent;
            EditHeightPercent = SelectedRow.HeightPercent;
            EditWidthPercent = SelectedRow.WidthPercent;
            EditGapPercent = SelectedRow.GapPercent;
            EditGapPercentText = LayoutPercentParsing.FormatLayoutPercent(EditGapPercent);
            EditColumnCount = Math.Clamp(SelectedRow.Columns.Count, 1, LabelLayout.MaxColumns);
            EditRowName = SelectedRow.Name ?? string.Empty;
            EditRowDividerTop = SelectedRow.DividerTop;
            EditRowDividerBottom = SelectedRow.DividerBottom;
            EditRowDividerWidthPercent = SelectedRow.DividerWidthPercent > 0 ? SelectedRow.DividerWidthPercent : 80.0;
            EditRowDividerThicknessText = SelectedRow.DividerThicknessPt > 0
                ? SelectedRow.DividerThicknessPt.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)
                : "0.5";
            OnPropertyChanged(nameof(ShowRowDividersOptions));
            EditRowAlignment = FindAlignmentOption(SelectedRow.Alignment);
            EditRowJustify = FindJustifyOption(SelectedRow.Justify);
            OnPropertyChanged(nameof(ShowRowGapEdit));
            OnPropertyChanged(nameof(CanEditRowHeight));
            OnPropertyChanged(nameof(ShowSingleColumnFieldPicker));
        }

        if (SelectedElement is not null)
        {
            SelectedElement.NormalizeFont();

            EditFieldKey = SelectedElement.FieldKey;
            EditFontSizeText = LayoutPercentParsing.FormatFontSize(SelectedElement.FontSizePt);
            EditFontFamily = LabelFontCatalog.Resolve(SelectedElement.FontFamily);
            EditFontBold = SelectedElement.FontBold;
            EditFontItalic = SelectedElement.FontItalic;
            EditFontUnderline = SelectedElement.FontUnderline;
            EditAlignment = FindAlignmentOption(SelectedElement.Alignment);
            EditVerticalAlignment = FindVerticalAlignmentOption(SelectedElement.VerticalAlignment);
            EditElementWidthPercent = SelectedElement.WidthPercent;
            EditElementMarginTop = SelectedElement.ClampedMarginTopPercent;
            EditElementMarginBottom = SelectedElement.ClampedMarginBottomPercent;
            EditElementMarginLeft = SelectedElement.ClampedMarginLeftPercent;
            EditElementMarginRight = SelectedElement.ClampedMarginRightPercent;
            EditBarcodeHri = SelectedElement.ShowHumanReadable;
            EditShowPrefix = SelectedElement.EffectiveShowPrefix;
            EditPrefixUseColon = SelectedElement.PrefixUseColon;
            EditPrefixOnNewLine = SelectedElement.PrefixOnNewLine;
            EditPrefixFontSizeText = LayoutPercentParsing.FormatFontSize(SelectedElement.EffectivePrefixFontSizePt);
            EditPrefixFontFamily = LabelFontCatalog.Resolve(SelectedElement.EffectivePrefixFontFamily);
            EditPrefixBold = SelectedElement.EffectivePrefixBold;
            EditPrefixItalic = SelectedElement.EffectivePrefixItalic;
            EditPrefixUnderline = SelectedElement.EffectivePrefixUnderline;
            RefreshFontSizeMaxHint();
        }
        else
        {
            FontSizeMaxHint = string.Empty;
        }

        _suppressEditSync = false;
        OnPropertyChanged(nameof(IsTextElementSelected));
        OnPropertyChanged(nameof(IsBarcodeSelected));
        OnPropertyChanged(nameof(ShowAdvancedPrefixOptions));
    }
}
