using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.ViewModels;

public partial class LayoutEditorViewModel : ObservableObject
{
    private readonly IProductTypeRepository _types;
    private readonly IProductRepository _products;
    private readonly ISettingsStore _settings;
    private readonly ILocalizationService _localization;
    private readonly IThemeService _theme;
    private readonly IBarcodeService _barcodes;
    private readonly ILabelPdfExportService _pdfExport;
    private readonly IFileDialogService _fileDialogs;
    private readonly SettingsViewModel _settingsViewModel;
    private readonly IConfirmationDialogService _confirmation;
    private readonly IDynamicFieldService _dynamicFields;
    private readonly SemaphoreSlim _layoutLoadGate = new(1, 1);
    private int _layoutLoadVersion;
    private bool _suppressEditSync;
    private bool _suppressTypeLoad;
    private bool _suppressPreviewSourceSync;
    private bool _suppressLayoutUiRefresh;
    private string? _loadedLayoutTypeId;
    private IReadOnlyList<Product> _allProducts = [];
    private const int PreviewSourcePageSize = 50;
    private const double PreviewCanvasMaxDip = 520.0;

    public event EventHandler<string>? LayoutSaved;

    public LayoutEditorViewModel(
        IProductTypeRepository types,
        IProductRepository products,
        ISettingsStore settings,
        ILocalizationService localization,
        IThemeService theme,
        IBarcodeService barcodes,
        ILabelPdfExportService pdfExport,
        IFileDialogService fileDialogs,
        SettingsViewModel settingsViewModel,
        IConfirmationDialogService? confirmation = null,
        IDynamicFieldService? dynamicFields = null)
    {
        _types = types;
        _products = products;
        _settings = settings;
        _localization = localization;
        _theme = theme;
        _barcodes = barcodes;
        _pdfExport = pdfExport;
        _fileDialogs = fileDialogs;
        _settingsViewModel = settingsViewModel;
        _confirmation = confirmation ?? new ConfirmationDialogService(localization);
        _dynamicFields = dynamicFields ?? new DynamicFieldService();
        _localization.LanguageChanged += (_, _) => RefreshLabels();
        _theme.ThemeChanged += (_, _) => OnPropertyChanged(nameof(IsDarkTheme));
        Rows.CollectionChanged += (_, _) => NotifyRowsStateChanged();
        RefreshLabels();
    }

    public bool IsDarkTheme => _theme.IsDark;

    public ObservableCollection<ProductType> Types { get; } = [];
    public ObservableCollection<LayoutRow> Rows { get; } = [];
    public ObservableCollection<string> FieldKeys { get; } = [];
    public ObservableCollection<string> AddableFieldKeys { get; } = [];
    public ObservableCollection<PreviewProductOption> PreviewSources { get; } = [];
    public ObservableCollection<PreviewSortOption> PreviewSortOptions { get; } = [];

    public IReadOnlyDictionary<string, string> SampleValues { get; private set; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public ObservableCollection<AlignmentOption> AlignmentOptions { get; } = [];
    public ObservableCollection<VerticalAlignmentOption> VerticalAlignmentOptions { get; } = [];
    public ObservableCollection<VerticalAlignmentOption> LayoutVerticalAlignmentOptions { get; } = [];
    public ObservableCollection<JustifyOption> JustifyOptions { get; } = [];
    public IReadOnlyList<LabelFontOption> FontOptions { get; } = LabelFontCatalog.All;

    [ObservableProperty] private ProductType? _selectedType;
    [ObservableProperty] private LayoutRow? _selectedRow;
    [ObservableProperty] private LayoutElement? _selectedElement;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _isStatusError;
    [ObservableProperty] private bool _isDirty;
    [ObservableProperty] private double _canvasWidth = 400;
    [ObservableProperty] private double _canvasHeight = 400;
    [ObservableProperty] private double _designWidthMm = 100;
    [ObservableProperty] private double _designHeightMm = 100;
    [ObservableProperty] private double _marginTopPercent = LabelLayout.DefaultMarginPercent;
    [ObservableProperty] private double _marginBottomPercent = LabelLayout.DefaultMarginPercent;
    [ObservableProperty] private double _marginLeftPercent = LabelLayout.DefaultMarginPercent;
    [ObservableProperty] private double _marginRightPercent = LabelLayout.DefaultMarginPercent;
    [ObservableProperty] private double _rowGapPercent = 2;
    [ObservableProperty] private string _rowGapPercentText = "2";
    [ObservableProperty] private double _columnGapPercent = LabelLayout.DefaultGapPercent;
    [ObservableProperty] private string _columnGapPercentText = "4";
    [ObservableProperty] private VerticalAlignmentOption? _editLayoutVerticalAlignment;
    [ObservableProperty] private LayoutSelectionScope _selectionScope = LayoutSelectionScope.Layout;
    [ObservableProperty] private bool _showTypePicker = true;
    [ObservableProperty] private bool _isPreviewOnly;
    [ObservableProperty] private bool _isCreateSession;
    [ObservableProperty] private bool _showInlineSave = true;
    [ObservableProperty] private string _pendingAddFieldKey = string.Empty;

    [ObservableProperty] private bool _editRowAutoHeight;
    public bool CanEditRowHeight => !EditRowAutoHeight;
    [ObservableProperty] private double _editRowMarginTop;
    [ObservableProperty] private double _editRowMarginBottom;
    [ObservableProperty] private double _editRowMarginLeft;
    [ObservableProperty] private double _editRowMarginRight;
    [ObservableProperty] private double _editHeightPercent;
    [ObservableProperty] private double _editWidthPercent = 100;
    [ObservableProperty] private double _editGapPercent;
    [ObservableProperty] private string _editGapPercentText = "4";
    [ObservableProperty] private int _editColumnCount = 1;
    [ObservableProperty] private string _editRowName = string.Empty;
    [ObservableProperty] private bool _editRowDividerTop;
    [ObservableProperty] private bool _editRowDividerBottom;
    [ObservableProperty] private double _editRowDividerWidthPercent = 80.0;
    [ObservableProperty] private string _editRowDividerThicknessText = "0.5";
    public bool ShowRowDividersOptions => EditRowDividerTop || EditRowDividerBottom;
    [ObservableProperty] private AlignmentOption? _editRowAlignment;
    [ObservableProperty] private JustifyOption? _editRowJustify;
    [ObservableProperty] private string _editFieldKey = string.Empty;
    [ObservableProperty] private string _editFontSizeText = "14";
    [ObservableProperty] private LabelFontOption? _editFontFamily;
    [ObservableProperty] private bool _editFontBold;
    [ObservableProperty] private bool _editFontItalic;
    [ObservableProperty] private bool _editFontUnderline;
    [ObservableProperty] private string _fontSizeMaxHint = string.Empty;
    [ObservableProperty] private AlignmentOption? _editAlignment;
    [ObservableProperty] private VerticalAlignmentOption? _editVerticalAlignment;
    [ObservableProperty] private double _editElementWidthPercent;
    [ObservableProperty] private double _editElementMarginTop;
    [ObservableProperty] private double _editElementMarginBottom;
    [ObservableProperty] private double _editElementMarginLeft;
    [ObservableProperty] private double _editElementMarginRight;
    [ObservableProperty] private bool _editBarcodeHri = true;
    [ObservableProperty] private bool _editShowPrefix;
    [ObservableProperty] private bool _editPrefixUseColon = true;
    [ObservableProperty] private bool _editPrefixOnNewLine;
    [ObservableProperty] private string _editPrefixFontSizeText = "14";
    [ObservableProperty] private LabelFontOption? _editPrefixFontFamily;
    [ObservableProperty] private bool _editPrefixBold;
    [ObservableProperty] private bool _editPrefixItalic;
    [ObservableProperty] private bool _editPrefixUnderline;

    [ObservableProperty] private string _rowAutoHeightLabel = string.Empty;
    [ObservableProperty] private string _rowMarginsLabel = string.Empty;
    [ObservableProperty] private string _templateLayoutNotice = string.Empty;

    [ObservableProperty] private string _pageTitle = string.Empty;
    [ObservableProperty] private string _saveLabel = string.Empty;
    [ObservableProperty] private string _exportPdfLabel = string.Empty;
    [ObservableProperty] private string _addRowLabel = string.Empty;
    [ObservableProperty] private string _deleteRowLabel = string.Empty;
    [ObservableProperty] private string _moveUpLabel = string.Empty;
    [ObservableProperty] private string _moveDownLabel = string.Empty;
    [ObservableProperty] private string _sectionLayoutLabel = string.Empty;
    [ObservableProperty] private string _sectionRowLabel = string.Empty;
    [ObservableProperty] private string _sectionElementLabel = string.Empty;
    [ObservableProperty] private string _marginTopLabel = string.Empty;
    [ObservableProperty] private string _marginBottomLabel = string.Empty;
    [ObservableProperty] private string _marginLeftLabel = string.Empty;
    [ObservableProperty] private string _marginRightLabel = string.Empty;
    [ObservableProperty] private string _heightPercentLabel = string.Empty;
    [ObservableProperty] private string _widthPercentLabel = string.Empty;
    [ObservableProperty] private string _gapPercentLabel = string.Empty;
    [ObservableProperty] private string _columnsLabel = string.Empty;
    [ObservableProperty] private string _rowNameLabel = string.Empty;
    [ObservableProperty] private string _rowAlignmentLabel = string.Empty;
    [ObservableProperty] private string _rowJustifyLabel = string.Empty;
    [ObservableProperty] private string _rowDividersSectionLabel = string.Empty;
    [ObservableProperty] private string _rowDividerTopLabel = string.Empty;
    [ObservableProperty] private string _rowDividerBottomLabel = string.Empty;
    [ObservableProperty] private string _rowDividerWidthLabel = string.Empty;
    [ObservableProperty] private string _rowDividerThicknessLabel = string.Empty;
    [ObservableProperty] private string _fieldKeyLabel = string.Empty;
    [ObservableProperty] private string _fontSizeLabel = string.Empty;
    [ObservableProperty] private string _fontFamilyLabel = string.Empty;
    [ObservableProperty] private string _fontBoldLabel = string.Empty;
    [ObservableProperty] private string _fontItalicLabel = string.Empty;
    [ObservableProperty] private string _fontUnderlineLabel = string.Empty;
    [ObservableProperty] private string _alignmentLabel = string.Empty;
    [ObservableProperty] private string _verticalAlignmentLabel = string.Empty;
    [ObservableProperty] private string _layoutVerticalAlignmentLabel = string.Empty;
    [ObservableProperty] private string _elementWidthPercentLabel = string.Empty;
    [ObservableProperty] private string _barcodeHriLabel = string.Empty;
    [ObservableProperty] private string _showPrefixLabel = string.Empty;
    [ObservableProperty] private string _prefixUseColonLabel = string.Empty;
    [ObservableProperty] private string _prefixOnNewLineLabel = string.Empty;
    [ObservableProperty] private string _prefixBoldLabel = string.Empty;
    [ObservableProperty] private string _prefixItalicLabel = string.Empty;
    [ObservableProperty] private string _prefixUnderlineLabel = string.Empty;
    [ObservableProperty] private string _prefixFontSizeLabel = string.Empty;
    [ObservableProperty] private string _prefixFontFamilyLabel = string.Empty;
    [ObservableProperty] private string _prefixStyleLabel = string.Empty;
    [ObservableProperty] private string _prefixPreviewLabel = string.Empty;
    [ObservableProperty] private string _elementLabel = string.Empty;
    [ObservableProperty] private string _dirtyHint = string.Empty;
    [ObservableProperty] private string _fieldFormattingHint = string.Empty;
    [ObservableProperty] private string _fieldRowHeightHint = string.Empty;
    [ObservableProperty] private string _rowElementHint = string.Empty;
    [ObservableProperty] private string _rowGapLabel = string.Empty;
    [ObservableProperty] private string _columnGapLabel = string.Empty;
    [ObservableProperty] private string _layoutNodeLabel = string.Empty;
    [ObservableProperty] private string _rowNodeFormat = string.Empty;
    [ObservableProperty] private string _moveLeftLabel = string.Empty;
    [ObservableProperty] private string _moveRightLabel = string.Empty;
    [ObservableProperty] private string _addFieldLabel = string.Empty;
    [ObservableProperty] private string _hierarchyTitle = string.Empty;
    [ObservableProperty] private string _layoutGuideTitle = string.Empty;
    [ObservableProperty] private string _layoutGuideStepOneBadge = string.Empty;
    [ObservableProperty] private string _layoutGuideStepOne = string.Empty;
    [ObservableProperty] private string _layoutGuideStepTwoBadge = string.Empty;
    [ObservableProperty] private string _layoutGuideStepTwo = string.Empty;
    [ObservableProperty] private string _layoutGuideStepThreeBadge = string.Empty;
    [ObservableProperty] private string _layoutGuideStepThree = string.Empty;
    [ObservableProperty] private string _emptyLayoutTitle = string.Empty;
    [ObservableProperty] private string _emptyLayoutBody = string.Empty;
    [ObservableProperty] private string _emptyLayoutStructureHint = string.Empty;
    [ObservableProperty] private string _structureSelectTip = string.Empty;
    [ObservableProperty] private string _miniTipLabel = string.Empty;
    [ObservableProperty] private string _rowSetupTip = string.Empty;
    [ObservableProperty] private string _previewClickTipLabel = string.Empty;
    [ObservableProperty] private string _previewClickTipBody = string.Empty;
    [ObservableProperty] private string _previewLabelSizeText = string.Empty;
    [ObservableProperty] private string _previewLabelSizePrefix = string.Empty;
    [ObservableProperty] private string _previewLabelSizeLink = string.Empty;
    [ObservableProperty] private string _previewLabelSizeSuffix = string.Empty;
    [ObservableProperty] private string _deleteFieldLabel = string.Empty;
    [ObservableProperty] private string _moveRowUpLabel = string.Empty;
    [ObservableProperty] private string _moveRowDownLabel = string.Empty;
    [ObservableProperty] private string _moveColumnLeftLabel = string.Empty;
    [ObservableProperty] private string _moveColumnRightLabel = string.Empty;
    [ObservableProperty] private PreviewProductOption? _selectedPreviewSource;
    [ObservableProperty] private string _previewSourceFilter = string.Empty;
    [ObservableProperty] private string _previewSourceLabel = string.Empty;
    [ObservableProperty] private string _previewSourceSearchLabel = string.Empty;
    [ObservableProperty] private string _previewSourceFilterPlaceholder = string.Empty;
    [ObservableProperty] private string _previewSourceDefaultLabel = string.Empty;
    [ObservableProperty] private string _previewSourceChooseLabel = string.Empty;
    [ObservableProperty] private string _previewSourceCloseLabel = string.Empty;
    [ObservableProperty] private string _previewSourceAcceptLabel = string.Empty;
    [ObservableProperty] private string _previewSourceSortLabel = string.Empty;
    [ObservableProperty] private string _previewSourceListLabel = string.Empty;
    [ObservableProperty] private string _previewSourceResultsFormat = string.Empty;
    [ObservableProperty] private string _previewSourcePrevPageLabel = string.Empty;
    [ObservableProperty] private string _previewSourceNextPageLabel = string.Empty;
    [ObservableProperty] private string _previewSourcePageFormat = string.Empty;
    [ObservableProperty] private bool _isPreviewSourcePickerOpen;
    [ObservableProperty] private int _previewSourcePage = 1;
    [ObservableProperty] private int _previewSourceMatchedCount;
    [ObservableProperty] private PreviewSortOption? _selectedPreviewSort;

    public bool ShowEditorChrome => !IsPreviewOnly;
    public bool ShowInspectorSave => ShowEditorChrome && ShowInlineSave;
    public bool ShowInspectorDirtyHint => ShowInspectorSave && IsDirty;
    public bool SuppressLayoutUiRefresh => _suppressLayoutUiRefresh;
    public bool IsBarcodeSelected => SelectedElement?.Kind == LayoutElementKind.Barcode;
    public bool IsTextElementSelected =>
        IsElementScope && SelectedElement is not null && SelectedElement.Kind == LayoutElementKind.Text;
    public bool ShowAdvancedPrefixOptions => IsTextElementSelected && EditShowPrefix;
    public bool HasRows => Rows.Count > 0;
    public bool ShowPreviewTip => ShowEditorChrome && SelectedType is not null && HasRows && !ShowRowSetupTip;
    public bool ShowRowSetupTip => ShowEditorChrome && HasRows && IsRowScope;
    public bool ShowEmptyLayoutState => ShowEditorChrome && SelectedType is not null && !HasRows;
    public bool ShowStructureSelectTip => ShowEditorChrome && SelectedType is not null && HasRows;
    public bool ShowLayoutAddRowTip => ShowEmptyLayoutState && IsLayoutScope;
    public bool ShowPreviewDataPanel => ShowEditorChrome && !IsCreateSession;
    public string PrefixPreviewText
    {
        get
        {
            if (!ShowAdvancedPrefixOptions || SelectedElement is null)
                return string.Empty;

            var parts = GetSampleTextParts(SelectedElement);
            if (!parts.HasGeneratedPrefix)
                return string.Empty;

            return parts.PrefixOnNewLine
                ? $"{parts.PrefixText}{Environment.NewLine}{parts.ValueText}"
                : parts.FullText;
        }
    }
    public bool HasSelectedRow => SelectedRow is not null;
    public bool HasSelectedElement => SelectedElement is not null;
    public bool IsLayoutScope => SelectionScope == LayoutSelectionScope.Layout;
    public bool IsRowScope => SelectionScope == LayoutSelectionScope.Row;
    public bool IsElementScope => SelectionScope == LayoutSelectionScope.Element;
    public bool CanEditRowJustify => IsRowScope && SelectedRow is not null && SelectedRow.Columns.Count > 1;
    public bool CanMoveColumn => IsElementScope
                                 && SelectedRow is not null
                                 && SelectedRow.Columns.Count > 1
                                 && SelectedElement is not null;
    public bool CanMoveRow => IsRowScope && Rows.Count > 1 && SelectedRow is not null;
    public bool CanMoveRowUp => CanMoveRow && SelectedRow is not null && Rows.IndexOf(SelectedRow) > 0;

    public bool CanMoveRowDown
    {
        get
        {
            if (!CanMoveRow || SelectedRow is null)
                return false;
            var index = Rows.IndexOf(SelectedRow);
            return index >= 0 && index < Rows.Count - 1;
        }
    }

    public bool CanMoveColumnLeft =>
        CanMoveColumn && SelectedRow is not null && SelectedElement is not null
        && SelectedRow.Columns.IndexOf(SelectedElement) > 0;

    public bool CanMoveColumnRight
    {
        get
        {
            if (!CanMoveColumn || SelectedRow is null || SelectedElement is null)
                return false;
            var index = SelectedRow.Columns.IndexOf(SelectedElement);
            return index >= 0 && index < SelectedRow.Columns.Count - 1;
        }
    }

    /// <summary>Edit actions for a row (move/delete/add field).</summary>
    public bool ShowRowEditSection => IsRowScope && SelectedRow is not null;

    /// <summary>Column gap applies to Fill / Start / Center / End (not Space* modes).</summary>
    public bool ShowRowGapEdit =>
        IsRowScope
        && (EditRowJustify?.Justify is null
            or RowJustify.Fill
            or RowJustify.Start
            or RowJustify.Center
            or RowJustify.End);

    /// <summary>Edit actions for a field (move/delete).</summary>
    public bool ShowElementEditSection => IsElementScope && SelectedElement is not null;

    public bool CanDeleteField => IsElementScope
                                  && SelectedRow is not null
                                  && SelectedElement is not null;

    public bool CanDeleteSelectedRow => IsRowScope && SelectedRow is not null && Rows.Count > 0;

    public bool CanAddField => !IsPreviewOnly
                               && IsRowScope
                               && SelectedRow is not null
                               && SelectedRow.Columns.Count < LabelLayout.MaxColumns
                               && AddableFieldKeys.Count > 0;

    public bool ShowAddFieldBar => CanAddField;
    public bool ShowRowEditActions => ShowEditorChrome && IsRowScope;
    public bool ShowFieldEditActions => ShowEditorChrome && IsElementScope;
    public bool ShowPreviewSourceFilter => PreviewSources.Count > 1;
    public bool ShowPreviewSourcePager => PreviewSourceTotalPages > 1;
    public bool CanPreviewSourcePageBack => PreviewSourcePage > 1;
    public bool CanPreviewSourcePageForward => PreviewSourcePage < PreviewSourceTotalPages;
    public string PreviewSourcePageText => string.Format(
        System.Globalization.CultureInfo.CurrentCulture,
        PreviewSourcePageFormat,
        PreviewSourcePage,
        PreviewSourceTotalPages);
    public string PreviewSourceResultsText => string.Format(
        System.Globalization.CultureInfo.CurrentCulture,
        PreviewSourceResultsFormat,
        PreviewSourceMatchedCount);

    private int PreviewSourceTotalPages => Math.Max(1, (int)Math.Ceiling(PreviewSourceMatchedCount / (double)PreviewSourcePageSize));

    public double ContentLeft => CanvasWidth * (Math.Clamp(MarginLeftPercent, 0, LabelLayout.MaxMarginPercent) / 100.0);
    public double ContentTop => CanvasHeight * (Math.Clamp(MarginTopPercent, 0, LabelLayout.MaxMarginPercent) / 100.0);
    public double ContentWidth => Math.Max(
        1,
        CanvasWidth * (1
                       - Math.Clamp(MarginLeftPercent, 0, LabelLayout.MaxMarginPercent) / 100.0
                       - Math.Clamp(MarginRightPercent, 0, LabelLayout.MaxMarginPercent) / 100.0));
    public double ContentHeight => Math.Max(
        1,
        CanvasHeight * (1
                        - Math.Clamp(MarginTopPercent, 0, LabelLayout.MaxMarginPercent) / 100.0
                        - Math.Clamp(MarginBottomPercent, 0, LabelLayout.MaxMarginPercent) / 100.0));
    public bool HasOuterMargin =>
        MarginTopPercent > 0 || MarginBottomPercent > 0 || MarginLeftPercent > 0 || MarginRightPercent > 0;

    private void NotifyMoveChrome()
    {
        OnPropertyChanged(nameof(CanMoveColumn));
        OnPropertyChanged(nameof(CanMoveRow));
        OnPropertyChanged(nameof(CanMoveRowUp));
        OnPropertyChanged(nameof(CanMoveRowDown));
        OnPropertyChanged(nameof(CanMoveColumnLeft));
        OnPropertyChanged(nameof(CanMoveColumnRight));
        OnPropertyChanged(nameof(CanEditRowJustify));
        OnPropertyChanged(nameof(CanDeleteField));
        OnPropertyChanged(nameof(CanDeleteSelectedRow));
        OnPropertyChanged(nameof(CanAddField));
        OnPropertyChanged(nameof(ShowAddFieldBar));
        OnPropertyChanged(nameof(ShowRowEditSection));
        OnPropertyChanged(nameof(ShowElementEditSection));
        OnPropertyChanged(nameof(ShowRowEditActions));
        OnPropertyChanged(nameof(ShowFieldEditActions));
    }

    private void BeginLayoutUiSwap()
    {
        _suppressLayoutUiRefresh = true;
        OnPropertyChanged(nameof(SuppressLayoutUiRefresh));
    }

    private void EndLayoutUiSwap()
    {
        _suppressLayoutUiRefresh = false;
        OnPropertyChanged(nameof(SuppressLayoutUiRefresh));
        NotifyRowsStateChanged();
    }

    private void NotifyRowsStateChanged()
    {
        OnPropertyChanged(nameof(HasRows));
        OnPropertyChanged(nameof(ShowPreviewTip));
        OnPropertyChanged(nameof(ShowRowSetupTip));
        OnPropertyChanged(nameof(ShowEmptyLayoutState));
        OnPropertyChanged(nameof(ShowStructureSelectTip));
        OnPropertyChanged(nameof(ShowLayoutAddRowTip));
        OnPropertyChanged(nameof(CanMoveRow));
        OnPropertyChanged(nameof(CanMoveRowUp));
        OnPropertyChanged(nameof(CanMoveRowDown));
        OnPropertyChanged(nameof(CanDeleteSelectedRow));
        OnPropertyChanged(nameof(ShowRowEditActions));
        OnPropertyChanged(nameof(ShowAddFieldBar));
    }

    public bool ShowSingleColumnFieldPicker => EditColumnCount == 1 && SelectedElement is not null;

    public void RefreshPreview()
    {
        OnPropertyChanged(nameof(Rows));
        OnPropertyChanged(nameof(PrefixPreviewText));
    }

    private void PackDraftRows()
    {
        var draft = new LabelLayout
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
            Rows = Rows.ToList()
        };
        draft.PackRows(SampleValues);

        if (SelectedRow is not null && SelectedRow.AutoHeight)
        {
            _suppressEditSync = true;
            EditHeightPercent = SelectedRow.HeightPercent;
            _suppressEditSync = false;
        }
    }

    private void MarkDirty()
    {
        IsDirty = true;
        PackDraftRows();
        NotifyMoveChrome();
        RefreshFontSizeMaxHint();
        RefreshPreview();
    }

    private void NotifyContentMetrics()
    {
        OnPropertyChanged(nameof(ContentLeft));
        OnPropertyChanged(nameof(ContentTop));
        OnPropertyChanged(nameof(ContentWidth));
        OnPropertyChanged(nameof(ContentHeight));
    }
}
