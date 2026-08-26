using CommunityToolkit.Mvvm.Input;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.ViewModels;

public partial class LayoutEditorViewModel
{
    public async Task RefreshAsync()
    {
        var selectedId = SelectedType?.Id;
        _allProducts = await _products.GetAllAsync();
        Types.Clear();
        foreach (var type in await _types.GetAllAsync())
            Types.Add(type);

        var match = string.IsNullOrWhiteSpace(selectedId)
            ? Types.FirstOrDefault()
            : Types.FirstOrDefault(t => string.Equals(t.Id, selectedId, StringComparison.OrdinalIgnoreCase))
              ?? Types.FirstOrDefault();

        _suppressTypeLoad = true;
        SelectedType = match;
        _suppressTypeLoad = false;
        RebuildFieldKeys();
        RebuildPreviewSources();
        RebuildSampleValues();
        await LoadLayoutAsync();
    }

    public async Task SelectTypeAsync(string? typeId, bool forceReload = false)
    {
        await ReloadTypesAsync();

        ProductType? match;
        if (string.IsNullOrWhiteSpace(typeId))
        {
            match = Types.FirstOrDefault();
        }
        else
        {
            match = Types.FirstOrDefault(t =>
                string.Equals(t.Id, typeId, StringComparison.OrdinalIgnoreCase));
            if (match is null)
                return;
        }

        var sameType = SelectedType is not null
                       && match is not null
                       && string.Equals(SelectedType.Id, match.Id, StringComparison.OrdinalIgnoreCase);
        var alreadyLoaded = sameType
                            && string.Equals(_loadedLayoutTypeId, match!.Id, StringComparison.OrdinalIgnoreCase);

        _suppressTypeLoad = true;
        SelectedType = match;
        _suppressTypeLoad = false;

        if (alreadyLoaded && !forceReload && !IsDirty)
        {
            RebuildFieldKeys();
            RebuildAddableFieldKeys();
            RebuildSampleValues();
            UpdateCanvasSize();
            NotifyContentMetrics();
            NotifyRowsStateChanged();
            RefreshPreview();
            return;
        }

        _allProducts = await _products.GetAllAsync();

        RebuildFieldKeys();
        RebuildPreviewSources();
        RebuildSampleValues();
        await LoadLayoutAsync();
    }

    public async Task BeginNewTypeLayoutAsync(string typeId)
    {
        if (string.IsNullOrWhiteSpace(typeId))
            return;

        IsCreateSession = true;
        await ReloadTypesAsync();
        _allProducts = await _products.GetAllAsync();

        var match = Types.FirstOrDefault(t =>
            string.Equals(t.Id, typeId, StringComparison.OrdinalIgnoreCase));
        if (match is null)
            return;

        _suppressTypeLoad = true;
        SelectedType = match;
        _suppressTypeLoad = false;
        RebuildFieldKeys();
        RebuildPreviewSources();
        RebuildSampleValues();
        await ResetToBlankLayoutAsync(typeId);
    }

    public void EndCreateSession()
    {
        if (!IsCreateSession)
            return;
        IsCreateSession = false;
    }

    private async Task ReloadTypesAsync()
    {
        Types.Clear();
        foreach (var type in await _types.GetAllAsync())
            Types.Add(type);
    }

    public async Task DiscardDraftAsync() => await LoadLayoutAsync();

    [RelayCommand]
    private async Task DiscardDraft() => await DiscardDraftAsync();

    private async Task LoadLayoutAsync()
    {
        var version = Interlocked.Increment(ref _layoutLoadVersion);
        await _layoutLoadGate.WaitAsync().ConfigureAwait(true);
        try
        {
            if (version != _layoutLoadVersion)
                return;

            if (SelectedType is null)
            {
                BeginLayoutUiSwap();
                try
                {
                    Rows.Clear();
                    SelectedRow = null;
                    SelectedElement = null;
                    _loadedLayoutTypeId = null;
                    IsDirty = false;
                }
                finally
                {
                    EndLayoutUiSwap();
                }

                RefreshPreview();
                return;
            }

            var layout = await _types.GetLayoutAsync(SelectedType.Id).ConfigureAwait(true);
            if (version != _layoutLoadVersion)
                return;

            layout ??= CreateBlankLayout();
            layout = CloneLayout(layout);
            layout.Normalize();
            var newRows = layout.Rows.Select(CloneRow).ToList();

            BeginLayoutUiSwap();
            try
            {
                DesignWidthMm = layout.DesignWidthMm;
                DesignHeightMm = layout.DesignHeightMm;
                _suppressEditSync = true;
                MarginTopPercent = layout.ClampedMarginTopPercent;
                MarginBottomPercent = layout.ClampedMarginBottomPercent;
                MarginLeftPercent = layout.ClampedMarginLeftPercent;
                MarginRightPercent = layout.ClampedMarginRightPercent;
                RowGapPercent = layout.RowGapPercent;
                ColumnGapPercent = layout.ColumnGapPercent;
                RowGapPercentText = LayoutPercentParsing.FormatLayoutPercent(RowGapPercent);
                ColumnGapPercentText = LayoutPercentParsing.FormatLayoutPercent(ColumnGapPercent);
                EditLayoutVerticalAlignment = FindLayoutVerticalAlignmentOption(layout.VerticalAlignment);
                _suppressEditSync = false;

                UpdateCanvasSize();
                Rows.Clear();
                foreach (var row in newRows)
                    Rows.Add(row);

                PackDraftRows();
                SelectionScope = LayoutSelectionScope.Layout;
                SelectedRow = null;
                SelectedElement = null;
                IsDirty = false;
                StatusMessage = string.Empty;
                IsStatusError = false;
                _loadedLayoutTypeId = SelectedType.Id;
                RebuildPreviewSources();
                RebuildSampleValues();
                NotifyContentMetrics();
            }
            finally
            {
                EndLayoutUiSwap();
            }

            RefreshPreview();
        }
        finally
        {
            _layoutLoadGate.Release();
        }
    }

    private void UpdateCanvasSize()
    {
        var labelSize = _settings.Load().LabelSize;
        var widthMm = Math.Max(0.1, labelSize.WidthMm);
        var heightMm = Math.Max(0.1, labelSize.HeightMm);
        var dpi = labelSize.Dpi <= 0 ? 203 : labelSize.Dpi;
        var aspect = widthMm / heightMm;
        var max = PreviewCanvasMaxDip;
        var nextWidth = max;
        var nextHeight = nextWidth / aspect;
        if (nextHeight > max)
        {
            nextHeight = max;
            nextWidth = nextHeight * aspect;
        }

        // Avoid tiny float churn that reflows Viewbox on every enter.
        if (Math.Abs(CanvasWidth - nextWidth) > 0.5)
            CanvasWidth = nextWidth;
        if (Math.Abs(CanvasHeight - nextHeight) > 0.5)
            CanvasHeight = nextHeight;

        PreviewLabelSizeText = _localization.Get(
            "Layout.PreviewLabelSizeFormat",
            LabelSizeCatalog.FormatMm(widthMm, heightMm),
            dpi);
    }

    private LabelLayout CreateBlankLayout()
    {
        var printSize = CurrentPrintSize();
        return new LabelLayout
        {
            DesignWidthMm = printSize.WidthMm,
            DesignHeightMm = printSize.HeightMm,
            DesignDpi = printSize.Dpi,
            MarginPercent = LabelLayout.DefaultMarginPercent,
            MarginTopPercent = LabelLayout.DefaultMarginPercent,
            MarginBottomPercent = LabelLayout.DefaultMarginPercent,
            MarginLeftPercent = LabelLayout.DefaultMarginPercent,
            MarginRightPercent = LabelLayout.DefaultMarginPercent,
            RowGapPercent = 2,
            ColumnGapPercent = LabelLayout.DefaultGapPercent,
            VerticalAlignment = LabelVerticalAlignment.Center,
            Rows = []
        };
    }

    public async Task ResetToBlankLayoutAsync(string typeId)
    {
        if (string.IsNullOrWhiteSpace(typeId))
            return;

        var blank = CreateBlankLayout();
        var save = await _types.SaveLayoutAsync(typeId, blank);
        if (save.IsFailure)
            return;

        BeginLayoutUiSwap();
        try
        {
            DesignWidthMm = blank.DesignWidthMm;
            DesignHeightMm = blank.DesignHeightMm;
            _suppressEditSync = true;
            MarginTopPercent = blank.ClampedMarginTopPercent;
            MarginBottomPercent = blank.ClampedMarginBottomPercent;
            MarginLeftPercent = blank.ClampedMarginLeftPercent;
            MarginRightPercent = blank.ClampedMarginRightPercent;
            RowGapPercent = blank.RowGapPercent;
            ColumnGapPercent = blank.ColumnGapPercent;
            RowGapPercentText = LayoutPercentParsing.FormatLayoutPercent(RowGapPercent);
            ColumnGapPercentText = LayoutPercentParsing.FormatLayoutPercent(ColumnGapPercent);
            EditLayoutVerticalAlignment = FindLayoutVerticalAlignmentOption(blank.VerticalAlignment);
            _suppressEditSync = false;

            UpdateCanvasSize();
            Rows.Clear();
            SelectedRow = null;
            SelectedElement = null;
            SelectionScope = LayoutSelectionScope.Layout;
            IsDirty = false;
            StatusMessage = string.Empty;
            IsStatusError = false;
            _loadedLayoutTypeId = typeId;
            NotifyContentMetrics();
        }
        finally
        {
            EndLayoutUiSwap();
        }

        RefreshPreview();
    }

    private LabelLayout BuildDraftLayout() => new()
    {
        DesignWidthMm = DesignWidthMm,
        DesignHeightMm = DesignHeightMm,
        DesignDpi = CurrentPrintSize().Dpi,
        MarginPercent = Math.Clamp(MarginLeftPercent, 0, LabelLayout.MaxMarginPercent),
        MarginTopPercent = Math.Clamp(MarginTopPercent, 0, LabelLayout.MaxMarginPercent),
        MarginBottomPercent = Math.Clamp(MarginBottomPercent, 0, LabelLayout.MaxMarginPercent),
        MarginLeftPercent = Math.Clamp(MarginLeftPercent, 0, LabelLayout.MaxMarginPercent),
        MarginRightPercent = Math.Clamp(MarginRightPercent, 0, LabelLayout.MaxMarginPercent),
        RowGapPercent = Math.Clamp(RowGapPercent, 0, 20),
        ColumnGapPercent = Math.Clamp(ColumnGapPercent, 0, 20),
        VerticalAlignment = EditLayoutVerticalAlignment?.Alignment ?? LabelVerticalAlignment.Top,
        Rows = Rows.Select(CloneRow).ToList()
    };

    [RelayCommand(CanExecute = nameof(CanSaveLayout))]
    private async Task SaveAsync()
    {
        if (SelectedType is null || !IsDirty)
            return;

        PackDraftRows();
        foreach (var row in Rows)
        {
            foreach (var el in row.Columns.Where(c => c.Kind == LayoutElementKind.Text))
                el.NormalizeFont();
        }

        var layout = BuildDraftLayout();
        layout.Normalize();
        layout.PackRows();

        var result = await _types.SaveLayoutAsync(SelectedType.Id, layout);
        IsStatusError = !result.IsSuccess;
        if (result.IsSuccess)
        {
            IsDirty = false;
            StatusMessage = _localization.Get("Success.Saved");
            EndCreateSession();
            LayoutSaved?.Invoke(this, SelectedType.Id);
        }
        else
        {
            StatusMessage = _localization.LocalizeMessage(result.Error);
        }

        RefreshPreview();
    }

    public async Task<Result> SaveLayoutDirectAsync()
    {
        if (SelectedType is null)
            return Result.Failure(ErrorKeys.TypeNotFound);

        PackDraftRows();
        foreach (var row in Rows)
        {
            foreach (var el in row.Columns.Where(c => c.Kind == LayoutElementKind.Text))
                el.NormalizeFont();
        }

        var layout = BuildDraftLayout();
        layout.Normalize();
        layout.PackRows();

        var result = await _types.SaveLayoutAsync(SelectedType.Id, layout);
        if (result.IsSuccess)
        {
            IsDirty = false;
            EndCreateSession();
        }
        return result;
    }

    private bool CanSaveLayout() => IsDirty && SelectedType is not null;

    private static LabelLayout CloneLayout(LabelLayout source) => source.Clone();

    private static LayoutRow CloneRow(LayoutRow source) => source.Clone();

    private static LayoutElement CloneElement(LayoutElement source) => source.Clone();
}
