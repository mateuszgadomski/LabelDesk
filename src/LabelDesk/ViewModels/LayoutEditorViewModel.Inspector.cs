using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.ViewModels;

public partial class LayoutEditorViewModel
{
    partial void OnMarginTopPercentChanged(double value) => SnapOuterMargin(value, v =>
    {
        if (Math.Abs(v - MarginTopPercent) > 0.01)
            MarginTopPercent = v;
    });

    partial void OnMarginBottomPercentChanged(double value) => SnapOuterMargin(value, v =>
    {
        if (Math.Abs(v - MarginBottomPercent) > 0.01)
            MarginBottomPercent = v;
    });

    partial void OnMarginLeftPercentChanged(double value) => SnapOuterMargin(value, v =>
    {
        if (Math.Abs(v - MarginLeftPercent) > 0.01)
            MarginLeftPercent = v;
    });

    partial void OnMarginRightPercentChanged(double value) => SnapOuterMargin(value, v =>
    {
        if (Math.Abs(v - MarginRightPercent) > 0.01)
            MarginRightPercent = v;
    });

    private void SnapOuterMargin(double value, Action<double> assignIfNeeded)
    {
        if (_suppressEditSync)
            return;

        var snapped = Math.Clamp(Math.Round(value), 0, LabelLayout.MaxMarginPercent);
        _suppressEditSync = true;
        assignIfNeeded(snapped);
        _suppressEditSync = false;
        NotifyContentMetrics();
        MarkDirty();
    }

    partial void OnRowGapPercentTextChanged(string value)
    {
        if (_suppressEditSync)
            return;
        if (!LayoutPercentParsing.TryParseLayoutPercent(value, out var parsed))
            return;
        ApplyRowGapPercent(parsed, rewriteText: false);
    }

    /// <summary>Normalize gap text when the field loses focus (allows typing 1,5 / 1.5).</summary>
    public void CommitRowGapPercentEdit()
    {
        if (!LayoutPercentParsing.TryParseLayoutPercent(RowGapPercentText, out var parsed))
            parsed = RowGapPercent;
        ApplyRowGapPercent(parsed, rewriteText: true);
    }

    private void ApplyRowGapPercent(double value, bool rewriteText)
    {
        var snapped = Math.Clamp(Math.Round(value, 1), 0, 20);
        _suppressEditSync = true;
        RowGapPercent = snapped;
        if (rewriteText)
            RowGapPercentText = LayoutPercentParsing.FormatLayoutPercent(snapped);
        _suppressEditSync = false;
        PackDraftRows();
        MarkDirty();
    }

    partial void OnColumnGapPercentTextChanged(string value)
    {
        if (_suppressEditSync)
            return;
        if (!LayoutPercentParsing.TryParseLayoutPercent(value, out var parsed))
            return;
        ApplyColumnGapPercent(parsed, rewriteText: false);
    }

    public void CommitColumnGapPercentEdit()
    {
        if (!LayoutPercentParsing.TryParseLayoutPercent(ColumnGapPercentText, out var parsed))
            parsed = ColumnGapPercent;
        ApplyColumnGapPercent(parsed, rewriteText: true);
    }

    private void ApplyColumnGapPercent(double value, bool rewriteText)
    {
        var snapped = Math.Clamp(Math.Round(value, 1), 0, 20);
        _suppressEditSync = true;
        ColumnGapPercent = snapped;
        if (rewriteText)
            ColumnGapPercentText = LayoutPercentParsing.FormatLayoutPercent(snapped);
        foreach (var row in Rows)
            row.GapPercent = ColumnGapPercent;
        if (SelectedRow is not null)
        {
            EditGapPercent = SelectedRow.GapPercent;
            EditGapPercentText = LayoutPercentParsing.FormatLayoutPercent(EditGapPercent);
        }
        _suppressEditSync = false;
        MarkDirty();
    }

    partial void OnEditGapPercentTextChanged(string value)
    {
        if (_suppressEditSync || SelectedRow is null)
            return;
        if (!LayoutPercentParsing.TryParseLayoutPercent(value, out var parsed))
            return;
        ApplyEditGapPercent(parsed, rewriteText: false);
    }

    public void CommitEditGapPercentEdit()
    {
        if (SelectedRow is null)
            return;
        if (!LayoutPercentParsing.TryParseLayoutPercent(EditGapPercentText, out var parsed))
            parsed = SelectedRow.GapPercent;
        ApplyEditGapPercent(parsed, rewriteText: true);
    }

    private void ApplyEditGapPercent(double value, bool rewriteText)
    {
        if (SelectedRow is null)
            return;
        var snapped = Math.Clamp(Math.Round(value, 1), 0, 20);
        SelectedRow.GapPercent = snapped;
        _suppressEditSync = true;
        EditGapPercent = snapped;
        if (rewriteText)
            EditGapPercentText = LayoutPercentParsing.FormatLayoutPercent(snapped);
        _suppressEditSync = false;
        MarkDirty();
    }


    partial void OnEditLayoutVerticalAlignmentChanged(VerticalAlignmentOption? value)
    {
        if (_suppressEditSync || value is null)
            return;
        PackDraftRows();
        MarkDirty();
    }

    partial void OnEditRowAutoHeightChanged(bool value)
    {
        OnPropertyChanged(nameof(CanEditRowHeight));
        if (_suppressEditSync || SelectedRow is null)
            return;

        SelectedRow.AutoHeight = value;
        if (value)
        {
            var layout = BuildDraftLayout();
            var contentH = Math.Max(0.1, layout.ContentHeightMm);
            var contentW = Math.Max(0.1, layout.ContentWidthMm);
            SelectedRow.HeightPercent = SelectedRow.CalculateAutoHeightPercent(contentH, SampleValues, contentW);
            _suppressEditSync = true;
            EditHeightPercent = SelectedRow.HeightPercent;
            _suppressEditSync = false;
        }

        PackDraftRows();
        MarkDirty();
    }

    partial void OnEditRowMarginTopChanged(double value) =>
        SnapRowMargin(value, v => EditRowMarginTop = v, v => SelectedRow!.MarginTopPercent = v);

    partial void OnEditRowMarginBottomChanged(double value) =>
        SnapRowMargin(value, v => EditRowMarginBottom = v, v => SelectedRow!.MarginBottomPercent = v);

    partial void OnEditRowMarginLeftChanged(double value) =>
        SnapRowMargin(value, v => EditRowMarginLeft = v, v => SelectedRow!.MarginLeftPercent = v);

    partial void OnEditRowMarginRightChanged(double value) =>
        SnapRowMargin(value, v => EditRowMarginRight = v, v => SelectedRow!.MarginRightPercent = v);

    private void SnapRowMargin(double value, Action<double> assignEdit, Action<double> assignRow)
    {
        if (_suppressEditSync || SelectedRow is null)
            return;

        var snapped = Math.Clamp(Math.Round(value), 0, LabelLayout.MaxMarginPercent);
        if (Math.Abs(snapped - value) > 0.01)
        {
            _suppressEditSync = true;
            assignEdit(snapped);
            _suppressEditSync = false;
        }

        assignRow(snapped);
        SelectedRow.MarginPercent = SelectedRow.ClampedMarginLeftPercent;
        PackDraftRows();
        MarkDirty();
    }

    partial void OnEditHeightPercentChanged(double value)
    {
        if (_suppressEditSync || SelectedRow is null)
            return;
        SelectedRow.HeightPercent = Math.Clamp(value, 1, 100);
        if (SelectedRow.YPercent + SelectedRow.HeightPercent > 100)
            SelectedRow.YPercent = Math.Max(0, 100 - SelectedRow.HeightPercent);
        PackDraftRows();
        MarkDirty();
    }

    partial void OnEditWidthPercentChanged(double value)
    {
        if (_suppressEditSync || SelectedRow is null)
            return;
        SelectedRow.WidthPercent = Math.Clamp(value, 1, 100);
        MarkDirty();
    }

    partial void OnEditRowAlignmentChanged(AlignmentOption? value)
    {
        if (_suppressEditSync || SelectedRow is null || value is null)
            return;
        SelectedRow.Alignment = value.Alignment;
        MarkDirty();
    }

    partial void OnEditRowJustifyChanged(JustifyOption? value)
    {
        if (_suppressEditSync || SelectedRow is null || value is null)
            return;
        SelectedRow.Justify = value.Justify;
        OnPropertyChanged(nameof(ShowRowGapEdit));
        MarkDirty();
    }

    partial void OnEditRowNameChanged(string value)
    {
        if (_suppressEditSync || SelectedRow is null)
            return;
        var name = (value ?? string.Empty).Trim();
        if (string.Equals(SelectedRow.Name, name, StringComparison.Ordinal))
            return;
        SelectedRow.Name = name;
        MarkDirty();
    }

    partial void OnEditRowDividerTopChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowRowDividersOptions));
        if (_suppressEditSync || SelectedRow is null)
            return;
        SelectedRow.DividerTop = value;
        RefreshPreview();
        MarkDirty();
    }

    partial void OnEditRowDividerBottomChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowRowDividersOptions));
        if (_suppressEditSync || SelectedRow is null)
            return;
        SelectedRow.DividerBottom = value;
        RefreshPreview();
        MarkDirty();
    }

    partial void OnEditRowDividerWidthPercentChanged(double value)
    {
        if (_suppressEditSync || SelectedRow is null)
            return;
        var snapped = Math.Clamp(Math.Round(value, 1), 5.0, 100.0);
        SelectedRow.DividerWidthPercent = snapped;
        RefreshPreview();
        MarkDirty();
    }

    partial void OnEditRowDividerThicknessTextChanged(string value)
    {
        if (_suppressEditSync || SelectedRow is null)
            return;
        if (string.IsNullOrWhiteSpace(value))
            return;
        var normalized = value.Trim().Replace(',', '.');
        if (!double.TryParse(normalized, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var pt))
            return;
        if (pt < 0.1 || pt > 12.0)
            return;
        SelectedRow.DividerThicknessPt = Math.Round(pt, 1);
        RefreshPreview();
        MarkDirty();
    }

    partial void OnEditFieldKeyChanged(string value)
    {
        if (_suppressEditSync || SelectedElement is null)
            return;
        SelectedElement.FieldKey = value ?? string.Empty;
        ApplyKindFromField(SelectedElement);
        OnPropertyChanged(nameof(IsBarcodeSelected));
        OnPropertyChanged(nameof(IsTextElementSelected));
        OnPropertyChanged(nameof(ShowAdvancedPrefixOptions));
        OnPropertyChanged(nameof(PrefixPreviewText));
        RefreshFontSizeMaxHint();
        RebuildAddableFieldKeys();
        RefreshPreview();
        MarkDirty();
    }

    partial void OnEditFontSizeTextChanged(string value)
    {
        if (_suppressEditSync || SelectedElement is null)
            return;

        if (!LayoutPercentParsing.TryParseFontSize(value, out var pt))
            return;

        // Allow values below Min while typing (e.g. "1" then "12"); do not rewrite the textbox.
        if (pt < 1 || pt > LabelFontCatalog.AbsoluteMaxFontSizePt)
            return;

        if (Math.Abs(SelectedElement.FontSizePt - pt) < 0.01)
            return;

        SelectedElement.FontSizePt = pt;
        RefreshFontSizeMaxHint();
        MarkDirty();
    }

    /// <summary>Clamp the in-progress font size when the field editor loses focus.</summary>
    public void CommitFontSizeEdit()
    {
        if (SelectedElement is null)
            return;

        if (!LayoutPercentParsing.TryParseFontSize(EditFontSizeText, out var pt))
            pt = SelectedElement.FontSizePt;

        pt = Math.Clamp(Math.Round(pt), LabelFontCatalog.MinFontSizePt, LabelFontCatalog.AbsoluteMaxFontSizePt);
        SelectedElement.FontSizePt = pt;

        _suppressEditSync = true;
        EditFontSizeText = LayoutPercentParsing.FormatFontSize(pt);
        _suppressEditSync = false;

        MarkDirty();
    }

    partial void OnEditFontFamilyChanged(LabelFontOption? value)
    {
        if (_suppressEditSync || SelectedElement is null || value is null)
            return;
        if (string.Equals(SelectedElement.FontFamily, value.Id, StringComparison.OrdinalIgnoreCase))
            return;
        SelectedElement.FontFamily = value.Id;
        MarkDirty();
    }

    partial void OnEditFontBoldChanged(bool value)
    {
        if (_suppressEditSync || SelectedElement is null)
            return;
        SelectedElement.FontBold = value;
        MarkDirty();
    }

    partial void OnEditFontItalicChanged(bool value)
    {
        if (_suppressEditSync || SelectedElement is null)
            return;
        SelectedElement.FontItalic = value;
        MarkDirty();
    }

    partial void OnEditFontUnderlineChanged(bool value)
    {
        if (_suppressEditSync || SelectedElement is null)
            return;
        SelectedElement.FontUnderline = value;
        MarkDirty();
    }

    partial void OnEditAlignmentChanged(AlignmentOption? value)
    {
        if (_suppressEditSync || SelectedElement is null || value is null)
            return;
        if (SelectedElement.Alignment == value.Alignment)
            return;
        SelectedElement.Alignment = value.Alignment;
        MarkDirty();
    }

    partial void OnEditVerticalAlignmentChanged(VerticalAlignmentOption? value)
    {
        if (_suppressEditSync || SelectedElement is null || value is null)
            return;
        if (SelectedElement.VerticalAlignment == value.Alignment)
            return;
        SelectedElement.VerticalAlignment = value.Alignment;
        MarkDirty();
    }

    partial void OnEditElementWidthPercentChanged(double value)
    {
        if (_suppressEditSync || SelectedElement is null || SelectedRow is null)
            return;

        var index = SelectedRow.Columns.IndexOf(SelectedElement);
        if (index < 0)
            return;

        var gapPct = SelectedRow.GapPercent > 0 ? SelectedRow.GapPercent : ColumnGapPercent;
        double next;
        if (value <= 0)
        {
            next = 0;
        }
        else
        {
            next = SelectedRow.ClampWidthPercent(index, value, gapPct);
            if (Math.Abs(next - value) > 0.05)
            {
                _suppressEditSync = true;
                EditElementWidthPercent = next;
                _suppressEditSync = false;
            }
        }

        if (Math.Abs(SelectedElement.WidthPercent - next) < 0.01)
            return;

        SelectedElement.WidthPercent = next;
        MarkDirty();
    }

    partial void OnEditElementMarginTopChanged(double value) =>
        SnapElementMargin(value, v => EditElementMarginTop = v, v => SelectedElement!.MarginTopPercent = v);

    partial void OnEditElementMarginBottomChanged(double value) =>
        SnapElementMargin(value, v => EditElementMarginBottom = v, v => SelectedElement!.MarginBottomPercent = v);

    partial void OnEditElementMarginLeftChanged(double value) =>
        SnapElementMargin(value, v => EditElementMarginLeft = v, v => SelectedElement!.MarginLeftPercent = v);

    partial void OnEditElementMarginRightChanged(double value) =>
        SnapElementMargin(value, v => EditElementMarginRight = v, v => SelectedElement!.MarginRightPercent = v);

    private void SnapElementMargin(double value, Action<double> assignEdit, Action<double> assignElement)
    {
        if (_suppressEditSync || SelectedElement is null)
            return;

        var snapped = Math.Clamp(Math.Round(value), 0, LabelLayout.MaxMarginPercent);
        if (Math.Abs(snapped - value) > 0.01)
        {
            _suppressEditSync = true;
            assignEdit(snapped);
            _suppressEditSync = false;
        }

        assignElement(snapped);
        SelectedElement.MarginPercent = SelectedElement.ClampedMarginLeftPercent;
        MarkDirty();
    }

    partial void OnEditBarcodeHriChanged(bool value)
    {
        if (_suppressEditSync || SelectedElement is null)
            return;
        SelectedElement.ShowHumanReadable = value;
        MarkDirty();
    }

    partial void OnEditShowPrefixChanged(bool value)
    {
        if (_suppressEditSync || SelectedElement is null)
            return;
        SelectedElement.ShowPrefix = value;
        OnPropertyChanged(nameof(ShowAdvancedPrefixOptions));
        OnPropertyChanged(nameof(PrefixPreviewText));
        MarkDirty();
    }

    partial void OnEditPrefixUseColonChanged(bool value)
    {
        if (_suppressEditSync || SelectedElement is null)
            return;
        if (SelectedElement.PrefixUseColon == value)
            return;
        SelectedElement.PrefixUseColon = value;
        OnPropertyChanged(nameof(PrefixPreviewText));
        MarkDirty();
    }

    partial void OnEditPrefixOnNewLineChanged(bool value)
    {
        if (_suppressEditSync || SelectedElement is null)
            return;
        if (SelectedElement.PrefixOnNewLine == value)
            return;
        SelectedElement.PrefixOnNewLine = value;
        OnPropertyChanged(nameof(PrefixPreviewText));
        MarkDirty();
    }

    partial void OnEditPrefixFontSizeTextChanged(string value)
    {
        if (_suppressEditSync || SelectedElement is null)
            return;

        if (!LayoutPercentParsing.TryParseFontSize(value, out var pt))
            return;

        if (pt < 1 || pt > LabelFontCatalog.AbsoluteMaxFontSizePt)
            return;

        if (SelectedElement.PrefixFontSizePt.HasValue && Math.Abs(SelectedElement.PrefixFontSizePt.Value - pt) < 0.01)
            return;

        SelectedElement.PrefixFontSizePt = pt;
        OnPropertyChanged(nameof(PrefixPreviewText));
        MarkDirty();
    }

    public void CommitPrefixFontSizeEdit()
    {
        if (SelectedElement is null)
            return;

        var current = SelectedElement.EffectivePrefixFontSizePt;
        if (!LayoutPercentParsing.TryParseFontSize(EditPrefixFontSizeText, out var pt))
            pt = current;

        pt = Math.Clamp(Math.Round(pt), LabelFontCatalog.MinFontSizePt, LabelFontCatalog.AbsoluteMaxFontSizePt);
        SelectedElement.PrefixFontSizePt = pt;

        _suppressEditSync = true;
        EditPrefixFontSizeText = LayoutPercentParsing.FormatFontSize(pt);
        _suppressEditSync = false;
        OnPropertyChanged(nameof(PrefixPreviewText));
        MarkDirty();
    }

    partial void OnEditPrefixFontFamilyChanged(LabelFontOption? value)
    {
        if (_suppressEditSync || SelectedElement is null || value is null)
            return;
        if (string.Equals(SelectedElement.EffectivePrefixFontFamily, value.Id, StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(SelectedElement.PrefixFontFamily))
            return;
        SelectedElement.PrefixFontFamily = value.Id;
        OnPropertyChanged(nameof(PrefixPreviewText));
        MarkDirty();
    }

    partial void OnEditPrefixBoldChanged(bool value)
    {
        if (_suppressEditSync || SelectedElement is null)
            return;
        if (SelectedElement.EffectivePrefixBold == value && SelectedElement.PrefixBold.HasValue)
            return;
        SelectedElement.PrefixBold = value;
        OnPropertyChanged(nameof(PrefixPreviewText));
        MarkDirty();
    }

    partial void OnEditPrefixItalicChanged(bool value)
    {
        if (_suppressEditSync || SelectedElement is null)
            return;
        if (SelectedElement.EffectivePrefixItalic == value && SelectedElement.PrefixItalic.HasValue)
            return;
        SelectedElement.PrefixItalic = value;
        OnPropertyChanged(nameof(PrefixPreviewText));
        MarkDirty();
    }

    partial void OnEditPrefixUnderlineChanged(bool value)
    {
        if (_suppressEditSync || SelectedElement is null)
            return;
        if (SelectedElement.EffectivePrefixUnderline == value && SelectedElement.PrefixUnderline.HasValue)
            return;
        SelectedElement.PrefixUnderline = value;
        OnPropertyChanged(nameof(PrefixPreviewText));
        MarkDirty();
    }
}
