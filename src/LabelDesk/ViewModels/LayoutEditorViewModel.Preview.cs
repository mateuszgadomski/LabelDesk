using System.IO;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.Input;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.ViewModels;

public partial class LayoutEditorViewModel
{
    [RelayCommand]
    private void TogglePreviewSourcePicker() => IsPreviewSourcePickerOpen = !IsPreviewSourcePickerOpen;

    [RelayCommand]
    private void ClosePreviewSourcePicker() => IsPreviewSourcePickerOpen = false;

    [RelayCommand]
    private void ConfirmPreviewSourcePicker() => IsPreviewSourcePickerOpen = false;

    [RelayCommand]
    private void PreviewSourcePreviousPage()
    {
        if (PreviewSourcePage <= 1)
            return;

        PreviewSourcePage--;
        RebuildPreviewSources();
    }

    [RelayCommand]
    private void PreviewSourceNextPage()
    {
        if (PreviewSourcePage >= PreviewSourceTotalPages)
            return;

        PreviewSourcePage++;
        RebuildPreviewSources();
    }

    [RelayCommand]
    private void ExportPdf()
    {
        try
        {
            PackDraftRows();
            foreach (var row in Rows)
            {
                foreach (var el in row.Columns)
                    el.NormalizeFont();
            }

            var layout = BuildDraftLayout();
            layout.Normalize();
            layout.PackRows(SampleValues);
            if (layout.Rows.Count == 0)
            {
                IsStatusError = true;
                StatusMessage = _localization.LocalizeMessage(ErrorKeys.LayoutMissing);
                return;
            }

            var printSize = CurrentPrintSize();
            var labels = LabelFieldDisplay.LabelsFromFields(SelectedType?.Fields);
            // Prefer localized display names for prefix in the PDF.
            if (SelectedType is not null)
            {
                foreach (var field in SelectedType.Fields)
                {
                    if (string.IsNullOrWhiteSpace(field.Key))
                        continue;
                    labels[field.Key] = _localization.GetFieldLabel(field.Key, field.DisplayName);
                }
            }

            var pdf = _pdfExport.ExportPdf(layout, printSize, SampleValues, labels);
            if (pdf.IsFailure)
            {
                IsStatusError = true;
                StatusMessage = _localization.LocalizeMessage(pdf.Error);
                return;
            }

            var suggested = $"{SanitizeFileName(SelectedType?.Name ?? "label")}-{LabelSizeCatalog.FormatMm(printSize.WidthMm, printSize.HeightMm).Replace('×', 'x').Replace(" ", "")}.pdf";
            var path = _fileDialogs.PickSavePdf(suggested);
            if (string.IsNullOrWhiteSpace(path))
                return;

            File.WriteAllBytes(path, pdf.Value);
            IsStatusError = false;
            StatusMessage = _localization.Get("Success.PdfExported");

            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path)
                {
                    UseShellExecute = true
                });
            }
            catch
            {
                // Saved; opening is best-effort.
            }
        }
        catch (Exception)
        {
            IsStatusError = true;
            StatusMessage = _localization.LocalizeMessage(ErrorKeys.ExportPdf);
        }
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(name.Select(c => invalid.Contains(c) ? '-' : c).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? "label" : cleaned;
    }

    /// <summary>Slot rectangle in canvas pixels for row/column (before element inset).</summary>
    public (double X, double Y, double Width, double Height) GetSlotRect(int rowIndex, int colIndex)
    {
        if (rowIndex < 0 || rowIndex >= Rows.Count)
            return (ContentLeft, ContentTop, 0, 0);

        var row = Rows[rowIndex];
        row.Normalize();
        var cols = Math.Clamp(row.Columns.Count, 1, LabelLayout.MaxColumns);
        colIndex = Math.Clamp(colIndex, 0, cols - 1);

        var rowTop = ContentTop + row.YPercent / 100.0 * ContentHeight;
        var rowHeight = Math.Max(1, row.HeightPercent / 100.0 * ContentHeight);
        var topMargin = (row.DividerTop ? Math.Max(row.ClampedMarginTopPercent, 1.5) : row.ClampedMarginTopPercent) / 100.0 * ContentHeight;
        var bottomMargin = (row.DividerBottom ? Math.Max(row.ClampedMarginBottomPercent, 1.5) : row.ClampedMarginBottomPercent) / 100.0 * ContentHeight;
        var rowInsetTop = topMargin;
        var rowInsetBottom = bottomMargin;
        var usableRowTop = rowTop + rowInsetTop;
        var usableRowHeight = Math.Max(1, rowHeight - rowInsetTop - rowInsetBottom);
        var (bandX, bandW) = row.ResolveBand(ContentLeft, ContentWidth);
        var gapPct = row.GapPercent > 0 ? row.GapPercent : ColumnGapPercent;
        var slots = row.ResolveSlots(bandX, bandW, gapPct);
        var (slotX, colWidth) = slots[colIndex];

        return (slotX, usableRowTop, colWidth, usableRowHeight);
    }

    /// <summary>Inner content rect after per-side element margin insets.</summary>
    public (double X, double Y, double Width, double Height) GetElementContentRect(
        int rowIndex,
        int colIndex)
    {
        var (x, y, w, h) = GetSlotRect(rowIndex, colIndex);
        if (rowIndex < 0 || rowIndex >= Rows.Count)
            return (x, y, w, h);

        var row = Rows[rowIndex];
        if (colIndex < 0 || colIndex >= row.Columns.Count)
            return (x, y, w, h);

        var el = row.Columns[colIndex];
        var insetLeft = el.ClampedMarginLeftPercent / 100.0 * w;
        var insetRight = el.ClampedMarginRightPercent / 100.0 * w;
        var insetTop = el.ClampedMarginTopPercent / 100.0 * h;
        var insetBottom = el.ClampedMarginBottomPercent / 100.0 * h;
        return (
            x + insetLeft,
            y + insetTop,
            Math.Max(1, w - insetLeft - insetRight),
            Math.Max(1, h - insetTop - insetBottom));
    }

    public string GetBarcodePayload(LayoutElement element)
    {
        if (SampleValues.TryGetValue(element.FieldKey ?? string.Empty, out var value)
            && !string.IsNullOrWhiteSpace(value))
            return value.Trim();

        // Valid EAN-13 sample so preview always has scannable geometry.
        return "5901234567893";
    }

    public FrameworkElement CreateBarcodePreview(
        LayoutElement element,
        double contentWidthDip,
        double contentHeightDip)
    {
        var printSize = CurrentPrintSize();
        var bar = IsDarkTheme
            ? (Brush)new SolidColorBrush(Color.FromRgb(236, 236, 236))
            : (Brush)new SolidColorBrush(Color.FromRgb(20, 24, 28));
        var bg = IsDarkTheme
            ? (Brush)new SolidColorBrush(Color.FromRgb(42, 42, 42))
            : (Brush)new SolidColorBrush(Color.FromRgb(252, 252, 253));
        var text = IsDarkTheme
            ? (Brush)new SolidColorBrush(Color.FromRgb(243, 243, 243))
            : (Brush)new SolidColorBrush(Color.FromRgb(20, 24, 28));
        bar.Freeze();
        bg.Freeze();
        text.Freeze();

        return BarcodePreviewPainter.Create(
            GetBarcodePayload(element),
            _barcodes,
            element,
            contentWidthDip,
            contentHeightDip,
            CanvasHeight,
            printSize,
            bar,
            bg,
            text);
    }

    public LabelTextParts GetSampleTextParts(LayoutElement element)
    {
        string text;
        if (SampleValues.TryGetValue(element.FieldKey ?? string.Empty, out var value)
            && !string.IsNullOrWhiteSpace(value))
        {
            text = value;
        }
        else if (!string.IsNullOrWhiteSpace(element.FieldKey))
        {
            text = element.Kind == LayoutElementKind.Barcode
                ? $"▮ {element.FieldKey}"
                : element.FieldKey;
        }
        else
        {
            text = element.Kind == LayoutElementKind.Barcode ? "▮ barcode" : "Sample";
        }

        if (element.Kind == LayoutElementKind.Barcode)
            return LabelTextParts.Plain(text);

        var field = SelectedType?.Fields.FirstOrDefault(f =>
            string.Equals(f.Key, element.FieldKey, StringComparison.OrdinalIgnoreCase));
        var displayName = field is null
            ? null
            : _localization.GetFieldLabel(field.Key, field.DisplayName);
        return LabelFieldDisplay.BuildTextParts(element, text, displayName);
    }

    public string GetSampleText(LayoutElement element)
    {
        return GetSampleTextParts(element).FullText;
    }

    public string GetRowCaption(LayoutRow row)
    {
        if (row.Columns.Count == 0)
            return "–";
        return string.Join(" | ", row.Columns.Select(c =>
            string.IsNullOrWhiteSpace(c.FieldKey) ? "…" : c.FieldKey));
    }

    public LabelSize CurrentPrintSize()
    {
        var size = _settings.Load().LabelSize;
        if (size.Dpi <= 0)
            size.Dpi = 203;
        return size;
    }

    public LabelLayout BuildMetricsLayout() => new()
    {
        DesignWidthMm = DesignWidthMm,
        DesignHeightMm = DesignHeightMm,
        DesignDpi = CurrentPrintSize().Dpi,
        MarginTopPercent = MarginTopPercent,
        MarginBottomPercent = MarginBottomPercent,
        MarginLeftPercent = MarginLeftPercent,
        MarginRightPercent = MarginRightPercent,
        RowGapPercent = RowGapPercent,
        ColumnGapPercent = ColumnGapPercent,
        VerticalAlignment = EditLayoutVerticalAlignment?.Alignment ?? LabelVerticalAlignment.Center,
        Rows = Rows.ToList()
    };

    public double GetMaxFontSizePtForElement(LayoutElement element)
    {
        var rowIndex = -1;
        var colIndex = -1;
        for (var i = 0; i < Rows.Count; i++)
        {
            var idx = Rows[i].Columns.IndexOf(element);
            if (idx < 0)
                continue;
            rowIndex = i;
            colIndex = idx;
            break;
        }

        if (rowIndex < 0 || colIndex < 0)
            return LabelFontCatalog.AbsoluteMaxFontSizePt;

        var layout = BuildMetricsLayout();
        layout.Normalize();

        var contentW = Math.Max(1.0, layout.ContentWidthMm);
        var contentH = Math.Max(1.0, layout.ContentHeightMm);

        var row = Rows[rowIndex];
        row.Normalize();

        var (_, bandW) = row.ResolveBand(0, contentW);
        var colsCount = Math.Max(1, row.Columns.Count);
        var el = row.Columns[colIndex];

        var colSlotWMm = Math.Max(5.0, (bandW / colsCount) * (el.WidthPercent > 0 ? (el.WidthPercent / 100.0 * colsCount) : 1.0));
        var colUsableWMm = Math.Max(5.0, colSlotWMm * (1.0 - (el.ClampedMarginLeftPercent + el.ClampedMarginRightPercent) / 100.0));

        var sampleText = GetSampleText(el);
        if (string.IsNullOrWhiteSpace(sampleText))
            sampleText = !string.IsNullOrWhiteSpace(el.FieldKey) ? el.FieldKey : "Sample";

        var lines = sampleText.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
        var longestLineLength = lines.Length > 0 ? lines.Max(l => l.Length) : sampleText.Length;
        longestLineLength = Math.Max(1, longestLineLength);

        var charWidthFactor = 0.3528 * (el.FontBold ? 0.58 : 0.52);
        var maxPtForWidth = colUsableWMm / (longestLineLength * charWidthFactor);

        if (!row.AutoHeight)
        {
            var slotHMm = Math.Max(1.0, row.HeightPercent / 100.0 * contentH);
            var elementMarginPct = el.ClampedMarginTopPercent + el.ClampedMarginBottomPercent;
            var usableHMm = Math.Max(1.0, slotHMm * (1.0 - elementMarginPct / 100.0));
            var numLines = Math.Max(1, lines.Length);
            var maxPtForHeight = usableHMm / (numLines * 0.3528 * 1.35);
            return Math.Clamp(Math.Floor(Math.Min(maxPtForWidth, maxPtForHeight)), LabelFontCatalog.MinFontSizePt, LabelFontCatalog.AbsoluteMaxFontSizePt);
        }

        return Math.Clamp(Math.Floor(maxPtForWidth), LabelFontCatalog.MinFontSizePt, LabelFontCatalog.AbsoluteMaxFontSizePt);
    }

    public double GetPreviewFontDip(LayoutElement element)
    {
        var printSize = CurrentPrintSize();
        var layout = BuildMetricsLayout();
        return LabelFontMetrics.PreviewFontDip(element.FontSizePt, layout, printSize, CanvasHeight);
    }

    private void RefreshFontSizeMaxHint()
    {
        if (SelectedElement is null || SelectedElement.Kind != LayoutElementKind.Text)
        {
            FontSizeMaxHint = string.Empty;
            return;
        }

        var max = GetMaxFontSizePtForElement(SelectedElement);
        FontSizeMaxHint = _localization.Get("Layout.FontSizeMaxHint", max);
    }

    private void RebuildSampleValues()
    {
        var sample = DataBootstrapper.CreateSampleValues(SelectedType);
        if (SelectedPreviewSource?.Product is { } product)
        {
            if (!string.IsNullOrWhiteSpace(product.Barcode))
                sample["barcode"] = product.Barcode;
            if (!string.IsNullOrWhiteSpace(product.Name))
                sample["name"] = product.Name;
            foreach (var pair in product.Fields)
            {
                if (!string.IsNullOrWhiteSpace(pair.Key))
                    sample[pair.Key] = pair.Value;
            }
        }

        // Template constants and dynamic fields come from template configuration
        if (SelectedType is not null)
        {
            foreach (var field in SelectedType.Fields.Where(f => f.Role == LabelFieldRole.TypeConstant))
            {
                if (SelectedType.Constants.TryGetValue(field.Key, out var constVal))
                    sample[field.Key] = constVal;
                else if (!string.IsNullOrWhiteSpace(field.DefaultValue))
                    sample[field.Key] = field.DefaultValue;
                else
                    sample[field.Key] = string.Empty;
            }

            foreach (var field in SelectedType.Fields.Where(f => f.Role == LabelFieldRole.Dynamic))
            {
                var ruleSpec = SelectedType.Constants.TryGetValue(field.Key, out var constRule) && !string.IsNullOrWhiteSpace(constRule)
                    ? constRule
                    : field.DefaultValue;
                sample[field.Key] = _dynamicFields.Evaluate(field, ruleSpec);
            }
        }

        SampleValues = sample;
        OnPropertyChanged(nameof(SampleValues));
        PackDraftRows();
    }

    private void RebuildPreviewSources()
    {
        var previousBarcode = SelectedPreviewSource?.Product?.Barcode;
        var typeId = SelectedType?.Id;
        var query = (PreviewSourceFilter ?? string.Empty).Trim();

        var filtered = _allProducts
            .Where(p => !string.IsNullOrWhiteSpace(typeId)
                        && string.Equals(p.TypeId, typeId, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(query))
        {
            filtered = filtered.Where(p =>
                p.Barcode.Contains(query, StringComparison.OrdinalIgnoreCase)
                || p.Name.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        IEnumerable<Product> sorted = filtered;
        if (string.Equals(SelectedPreviewSort?.Id, "barcode", StringComparison.OrdinalIgnoreCase))
        {
            sorted = sorted
                .OrderBy(p => p.Barcode, StringComparer.OrdinalIgnoreCase)
                .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase);
        }
        else
        {
            sorted = sorted
                .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(p => p.Barcode, StringComparer.OrdinalIgnoreCase);
        }

        var options = sorted
            .Select(p => new PreviewProductOption(
                p,
                string.IsNullOrWhiteSpace(p.Name) ? p.Barcode : $"{p.Name} ({p.Barcode})"))
            .ToList();

        PreviewSourceMatchedCount = options.Count;
        var page = Math.Clamp(PreviewSourcePage, 1, PreviewSourceTotalPages);
        if (!string.IsNullOrWhiteSpace(previousBarcode))
        {
            var previousIndex = options.FindIndex(o =>
                o.Product is not null
                && string.Equals(o.Product.Barcode, previousBarcode, StringComparison.OrdinalIgnoreCase));
            if (previousIndex >= 0)
                page = previousIndex / PreviewSourcePageSize + 1;
        }

        PreviewSourcePage = page;
        var pagedOptions = options
            .Skip((PreviewSourcePage - 1) * PreviewSourcePageSize)
            .Take(PreviewSourcePageSize)
            .ToList();

        _suppressPreviewSourceSync = true;
        PreviewSources.Clear();
        PreviewSources.Add(new PreviewProductOption(null, PreviewSourceDefaultLabel));
        foreach (var option in pagedOptions)
            PreviewSources.Add(option);

        SelectedPreviewSource = PreviewSources.FirstOrDefault(o =>
                                   o.Product is not null
                                   && !string.IsNullOrWhiteSpace(previousBarcode)
                                   && string.Equals(o.Product.Barcode, previousBarcode, StringComparison.OrdinalIgnoreCase))
                               ?? PreviewSources.FirstOrDefault(o => o.Product is not null)
                               ?? PreviewSources.FirstOrDefault();
        _suppressPreviewSourceSync = false;

        OnPropertyChanged(nameof(ShowPreviewSourceFilter));
        OnPropertyChanged(nameof(ShowPreviewSourcePager));
        OnPropertyChanged(nameof(CanPreviewSourcePageBack));
        OnPropertyChanged(nameof(CanPreviewSourcePageForward));
        OnPropertyChanged(nameof(PreviewSourcePageText));
        RebuildSampleValues();
    }

    public async Task SelectPreviewProductAsync(string barcode)
    {
        _allProducts = await _products.GetAllAsync();
        RebuildPreviewSources();
        var match = PreviewSources.FirstOrDefault(o =>
            o.Product is not null
            && string.Equals(o.Product.Barcode, barcode, StringComparison.OrdinalIgnoreCase));
        if (match is not null)
        {
            SelectedPreviewSource = match;
            RebuildSampleValues();
            RefreshPreview();
        }
    }

    private void RebuildPreviewSortOptions()
    {
        var current = SelectedPreviewSort?.Id ?? "name";
        _suppressPreviewSourceSync = true;
        PreviewSortOptions.Clear();
        PreviewSortOptions.Add(new PreviewSortOption("name", _localization.Get("Layout.PreviewSourceSortName")));
        PreviewSortOptions.Add(new PreviewSortOption("barcode", _localization.Get("Layout.PreviewSourceSortBarcode")));
        SelectedPreviewSort = PreviewSortOptions.FirstOrDefault(o =>
                                  string.Equals(o.Id, current, StringComparison.OrdinalIgnoreCase))
                              ?? PreviewSortOptions.First();
        _suppressPreviewSourceSync = false;
    }
}
