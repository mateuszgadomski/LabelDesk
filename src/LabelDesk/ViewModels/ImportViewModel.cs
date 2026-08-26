using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.ViewModels;

public sealed class RuleTypeOption(ExtractionRuleType type, string displayName)
{
    public ExtractionRuleType Type { get; } = type;
    public string DisplayName { get; } = displayName;
}

public sealed class DuplicateStrategyOption(DuplicateStrategy strategy, string displayName)
{
    public DuplicateStrategy Strategy { get; } = strategy;
    public string DisplayName { get; } = displayName;
}

public partial class ImportFieldMappingViewModel : ObservableObject
{
    public event EventHandler? RuleChanged;

    public ImportFieldMappingViewModel(
        string key,
        string displayName,
        bool isSystemField,
        bool isRequired,
        bool isTypeConstant = false,
        string constantValue = "",
        string typeConstantBanner = "")
    {
        TargetFieldKey = key;
        TargetFieldDisplayName = displayName;
        IsSystemField = isSystemField;
        IsRequired = isRequired;
        IsTypeConstant = isTypeConstant;
        ConstantValue = constantValue;
        TypeConstantBanner = typeConstantBanner;
    }

    public string TargetFieldKey { get; }
    public string TargetFieldDisplayName { get; }
    public bool IsSystemField { get; }
    public bool IsRequired { get; }
    public bool IsTypeConstant { get; }
    public string ConstantValue { get; }
    public string TypeConstantBanner { get; set; }
    public bool IsEditable => !IsTypeConstant;

    [ObservableProperty] private string _selectedSourceColumn = string.Empty;
    [ObservableProperty] private ExtractionRuleType _ruleType = ExtractionRuleType.EntireValue;
    [ObservableProperty] private string _startMarker = string.Empty;
    [ObservableProperty] private string _endMarker = string.Empty;
    [ObservableProperty] private string _prefixToRemove = string.Empty;
    [ObservableProperty] private int _wordCount;
    [ObservableProperty] private int _skipWords;
    [ObservableProperty] private string _regexPattern = string.Empty;
    [ObservableProperty] private string _fallbackValue = string.Empty;
    [ObservableProperty] private bool _trimWhitespace = true;

    public bool ShowFixedValue => RuleType == ExtractionRuleType.FixedValue;
    public bool ShowGeneralParameters => RuleType != ExtractionRuleType.FixedValue;
    public bool ShowStartMarker => RuleType is ExtractionRuleType.AfterText or ExtractionRuleType.BetweenTexts;
    public bool ShowEndMarker => RuleType is ExtractionRuleType.BetweenTexts;
    public bool ShowPrefixToRemove => RuleType is ExtractionRuleType.RemovePrefix;
    public bool ShowWordCount => RuleType is ExtractionRuleType.AfterText or ExtractionRuleType.BetweenTexts or ExtractionRuleType.RemovePrefix or ExtractionRuleType.WordSlice;
    public bool ShowSkipWords => RuleType is ExtractionRuleType.WordSlice;
    public bool ShowRegexPattern => RuleType is ExtractionRuleType.Regex;

    partial void OnSelectedSourceColumnChanged(string value) => RuleChanged?.Invoke(this, EventArgs.Empty);
    partial void OnRuleTypeChanged(ExtractionRuleType value)
    {
        OnPropertyChanged(nameof(ShowFixedValue));
        OnPropertyChanged(nameof(ShowGeneralParameters));
        OnPropertyChanged(nameof(ShowStartMarker));
        OnPropertyChanged(nameof(ShowEndMarker));
        OnPropertyChanged(nameof(ShowPrefixToRemove));
        OnPropertyChanged(nameof(ShowWordCount));
        OnPropertyChanged(nameof(ShowSkipWords));
        OnPropertyChanged(nameof(ShowRegexPattern));
        RuleChanged?.Invoke(this, EventArgs.Empty);
    }
    partial void OnStartMarkerChanged(string value) => RuleChanged?.Invoke(this, EventArgs.Empty);
    partial void OnEndMarkerChanged(string value) => RuleChanged?.Invoke(this, EventArgs.Empty);
    partial void OnPrefixToRemoveChanged(string value) => RuleChanged?.Invoke(this, EventArgs.Empty);
    partial void OnWordCountChanged(int value) => RuleChanged?.Invoke(this, EventArgs.Empty);
    partial void OnSkipWordsChanged(int value) => RuleChanged?.Invoke(this, EventArgs.Empty);
    partial void OnRegexPatternChanged(string value) => RuleChanged?.Invoke(this, EventArgs.Empty);
    partial void OnFallbackValueChanged(string value) => RuleChanged?.Invoke(this, EventArgs.Empty);
    partial void OnTrimWhitespaceChanged(bool value) => RuleChanged?.Invoke(this, EventArgs.Empty);

    public ImportColumnMapping ToMapping() => new()
    {
        TargetFieldKey = TargetFieldKey,
        TargetFieldDisplayName = TargetFieldDisplayName,
        IsSystemField = IsSystemField,
        IsRequired = IsRequired,
        IsTypeConstant = IsTypeConstant,
        ConstantValue = ConstantValue,
        SourceColumnName = SelectedSourceColumn,
        Rule = new TextExtractionRule
        {
            RuleType = RuleType,
            StartMarker = StartMarker,
            EndMarker = EndMarker,
            PrefixToRemove = PrefixToRemove,
            WordCount = WordCount,
            SkipWords = SkipWords,
            RegexPattern = RegexPattern,
            FallbackValue = FallbackValue,
            TrimWhitespace = TrimWhitespace
        }
    };
}

public sealed class ImportPreviewFieldDetail
{
    public string FieldName { get; set; } = string.Empty;
    public string FieldKey { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string SourceInfo { get; set; } = string.Empty;
    public bool IsSystem { get; set; }
    public bool IsConstant { get; set; }
}

public sealed class ImportPreviewRowViewModel
{
    public int RowNumber { get; set; }
    public string BarcodePreview { get; set; } = string.Empty;
    public string NamePreview { get; set; } = string.Empty;
    public bool IsBarcodeValid { get; set; }
    public bool IsNameValid { get; set; }
    public List<ImportPreviewFieldDetail> AllFields { get; set; } = [];
    public string CustomFieldsSummary { get; set; } = string.Empty;
    public string StatusText { get; set; } = string.Empty;
    public bool HasError => !IsBarcodeValid || !IsNameValid;
}

public partial class ImportViewModel : ObservableObject, IPageChrome
{
    private readonly IProductTypeRepository _typeRepository;
    private readonly IFileTableReader _tableReader;
    private readonly IProductImportService _importService;
    private readonly ITextExtractionEngine _extractionEngine;
    private readonly IBarcodeService _barcodeService;
    private readonly IFileDialogService _fileDialog;
    private readonly INavigationService _navigation;
    private readonly ILocalizationService _localization;
    private CancellationTokenSource? _importCts;

    public ImportViewModel(
        IProductTypeRepository typeRepository,
        IFileTableReader tableReader,
        IProductImportService importService,
        ITextExtractionEngine extractionEngine,
        IBarcodeService barcodeService,
        IFileDialogService fileDialog,
        INavigationService navigation,
        ILocalizationService localization)
    {
        _typeRepository = typeRepository;
        _tableReader = tableReader;
        _importService = importService;
        _extractionEngine = extractionEngine;
        _barcodeService = barcodeService;
        _fileDialog = fileDialog;
        _navigation = navigation;
        _localization = localization;

        _localization.LanguageChanged += (_, _) => RefreshLabels();
        RefreshLabels();
    }

    public ObservableCollection<ProductType> ProductTypes { get; } = [];
    public ObservableCollection<string> AvailableSourceColumns { get; } = [];
    public ObservableCollection<RuleTypeOption> RuleTypeOptions { get; } = [];
    public ObservableCollection<DuplicateStrategyOption> DuplicateStrategies { get; } = [];
    public ObservableCollection<ImportFieldMappingViewModel> FieldMappings { get; } = [];
    public ObservableCollection<ImportPreviewRowViewModel> PreviewRows { get; } = [];
    public ObservableCollection<ImportRowResult> LogRows { get; } = [];

    // Step state
    [ObservableProperty] private int _currentStep = 1; // 1 = File & Type, 2 = Mapping & Rules, 3 = Progress & Report
    public bool IsStep1 => CurrentStep == 1;
    public bool IsStep2 => CurrentStep == 2;
    public bool IsStep3 => CurrentStep == 3;

    // Step 1 Properties
    [ObservableProperty] private ProductType? _selectedType;
    [ObservableProperty] private string _sourceFilePath = string.Empty;
    [ObservableProperty] private string _sourceFileName = string.Empty;
    [ObservableProperty] private int _totalFileRows;
    [ObservableProperty] private ParsedTableData? _loadedTableData;
    [ObservableProperty] private string _fileLoadError = string.Empty;

    // Step 2 Properties
    [ObservableProperty] private DuplicateStrategy _selectedDuplicateStrategy = DuplicateStrategy.Update;
    [ObservableProperty] private ImportPreviewRowViewModel? _selectedPreviewRowForDetails;
    [ObservableProperty] private bool _isPreviewDetailsOpen;

    // Step 3 Properties
    [ObservableProperty] private bool _isImporting;
    [ObservableProperty] private double _importProgressPercentage;
    [ObservableProperty] private string _importProgressText = string.Empty;
    [ObservableProperty] private ImportSummary? _summary;
    [ObservableProperty] private string _logFilter = "All"; // All, ErrorsOnly, SuccessOnly

    // Status
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _isStatusError;

    // Localized UI labels (bound from XAML)
    [ObservableProperty] private string _wizardTitle = string.Empty;
    [ObservableProperty] private string _wizardDescription = string.Empty;
    [ObservableProperty] private string _tutorialButtonLabel = string.Empty;
    [ObservableProperty] private string _step1ChooseTemplateLabel = string.Empty;
    [ObservableProperty] private string _step1ChooseFileLabel = string.Empty;
    [ObservableProperty] private string _browseButtonLabel = string.Empty;
    [ObservableProperty] private string _proceedToMappingLabel = string.Empty;
    [ObservableProperty] private string _fileLoadedSummaryText = string.Empty;
    [ObservableProperty] private string _templateLabel = string.Empty;
    [ObservableProperty] private string _fileLabel = string.Empty;
    [ObservableProperty] private string _duplicatePolicyShortLabel = string.Empty;
    [ObservableProperty] private string _guideTitle = string.Empty;
    [ObservableProperty] private string _guideBody = string.Empty;
    [ObservableProperty] private string _seeExamplesButtonLabel = string.Empty;
    [ObservableProperty] private string _mappingTitle = string.Empty;
    [ObservableProperty] private string _sourceColumnHeader = string.Empty;
    [ObservableProperty] private string _ruleTransformHeader = string.Empty;
    [ObservableProperty] private string _paramsHeader = string.Empty;
    [ObservableProperty] private string _systemFieldBadge = string.Empty;
    [ObservableProperty] private string _typeConstantBadge = string.Empty;
    [ObservableProperty] private string _livePreviewTitleStep2 = string.Empty;
    [ObservableProperty] private string _colPreviewRow = string.Empty;
    [ObservableProperty] private string _colPreviewBarcode = string.Empty;
    [ObservableProperty] private string _colPreviewName = string.Empty;
    [ObservableProperty] private string _colPreviewAllFields = string.Empty;
    [ObservableProperty] private string _viewFieldsButtonLabel = string.Empty;
    [ObservableProperty] private string _colPreviewStatus = string.Empty;
    [ObservableProperty] private string _importingTitle = string.Empty;
    [ObservableProperty] private string _cancelImportLabel = string.Empty;
    [ObservableProperty] private string _summaryTitle = string.Empty;
    [ObservableProperty] private string _summaryImportedShort = string.Empty;
    [ObservableProperty] private string _summaryUpdatedShort = string.Empty;
    [ObservableProperty] private string _summarySkippedShort = string.Empty;
    [ObservableProperty] private string _summaryErrorsShort = string.Empty;
    [ObservableProperty] private string _importAnotherLabel = string.Empty;
    [ObservableProperty] private string _exportLogLabel = string.Empty;
    [ObservableProperty] private string _goToLabelsLabel = string.Empty;
    [ObservableProperty] private string _logTableTitleStep3 = string.Empty;
    [ObservableProperty] private string _colLogRow = string.Empty;
    [ObservableProperty] private string _colLogBarcode = string.Empty;
    [ObservableProperty] private string _colLogName = string.Empty;
    [ObservableProperty] private string _colLogStatus = string.Empty;
    [ObservableProperty] private string _previewDetailsTitle = string.Empty;
    [ObservableProperty] private string _previewDetailsSubtitle = string.Empty;
    [ObservableProperty] private string _closeButtonLabel = string.Empty;
    [ObservableProperty] private string _fixedValueLabel = string.Empty;
    [ObservableProperty] private string _fixedValueTooltip = string.Empty;
    [ObservableProperty] private string _fixedValueExamplePlaceholder = string.Empty;
    [ObservableProperty] private string _startMarkerTooltip = string.Empty;
    [ObservableProperty] private string _startMarkerExamplePlaceholder = string.Empty;
    [ObservableProperty] private string _endMarkerToLabel = string.Empty;
    [ObservableProperty] private string _endMarkerTooltip = string.Empty;
    [ObservableProperty] private string _endMarkerExamplePlaceholder = string.Empty;
    [ObservableProperty] private string _prefixTooltip = string.Empty;
    [ObservableProperty] private string _prefixExamplePlaceholder = string.Empty;
    [ObservableProperty] private string _wordCountLabel = string.Empty;
    [ObservableProperty] private string _wordCountTooltip = string.Empty;
    [ObservableProperty] private string _regexTooltip = string.Empty;
    [ObservableProperty] private string _regexPlaceholder = string.Empty;
    [ObservableProperty] private string _whenEmptyLabel = string.Empty;
    [ObservableProperty] private string _fallbackTooltip = string.Empty;
    [ObservableProperty] private string _fallbackExamplePlaceholder = string.Empty;

    // IPageChrome implementation
    public string ChromeTitle => _localization.Get("Import.Title");
    public string ChromeDescription => CurrentStep switch
    {
        1 => _localization.Get("Import.Step1Desc"),
        2 => _localization.Get("Import.Step2Desc"),
        3 => _localization.Get("Import.Step3Desc"),
        _ => string.Empty
    };
    public bool ShowChromeBack => CurrentStep > 1 && !IsImporting;
    public string ChromeBackLabel => _localization.Get("Import.BackButton");
    public bool ShowChromePrimary => CurrentStep == 2 && !IsImporting;
    public string ChromePrimaryLabel => _localization.Get("Import.StartImportButton");
    public bool ChromePrimaryEnabled => HasValidMappings;
    public string ChromePrimaryHint => string.Empty;
    public bool ShowChromeSecondary => false;
    public string ChromeSecondaryLabel => string.Empty;
    public bool ChromeSecondaryEnabled => false;
    public bool ShowChromeTertiary => false;
    public string ChromeTertiaryLabel => string.Empty;
    public bool ChromeTertiaryEnabled => false;
    public string ChromeStatusMessage => StatusMessage;
    public bool ChromeIsStatusError => IsStatusError;
    public ICommand? ChromeBackCommand => new RelayCommand(GoBack);
    public ICommand? ChromePrimaryCommand => StartImportCommand;
    public ICommand? ChromeSecondaryCommand => null;
    public ICommand? ChromeTertiaryCommand => null;

    public bool HasValidMappings =>
        FieldMappings.Any(m => m.TargetFieldKey == "barcode" && (!string.IsNullOrWhiteSpace(m.SelectedSourceColumn) || (m.RuleType == ExtractionRuleType.FixedValue && !string.IsNullOrWhiteSpace(m.FallbackValue)))) &&
        FieldMappings.Any(m => m.TargetFieldKey == "name" && (!string.IsNullOrWhiteSpace(m.SelectedSourceColumn) || (m.RuleType == ExtractionRuleType.FixedValue && !string.IsNullOrWhiteSpace(m.FallbackValue))));

    public bool CanProceedToStep2 => SelectedType is not null && LoadedTableData is not null && LoadedTableData.TotalRows > 0;

    public async Task InitializeAsync()
    {
        var types = await _typeRepository.GetAllAsync();
        ProductTypes.Clear();
        foreach (var t in types)
            ProductTypes.Add(t);

        if (SelectedType is null && ProductTypes.Count > 0)
            SelectedType = ProductTypes[0];
    }

    [RelayCommand]
    public void Reset()
    {
        CurrentStep = 1;
        SourceFilePath = string.Empty;
        SourceFileName = string.Empty;
        TotalFileRows = 0;
        LoadedTableData = null;
        FileLoadError = string.Empty;
        FileLoadedSummaryText = string.Empty;
        FieldMappings.Clear();
        AvailableSourceColumns.Clear();
        PreviewRows.Clear();
        LogRows.Clear();
        Summary = null;
        IsImporting = false;
        ImportProgressPercentage = 0;
        ImportProgressText = string.Empty;
        StatusMessage = string.Empty;
        IsStatusError = false;
        NotifyStepChanged();
    }

    [RelayCommand]
    private void OpenTutorial()
    {
        var dialog = new Views.ImportTutorialDialog(_localization)
        {
            Owner = System.Windows.Application.Current?.MainWindow
        };
        dialog.ShowDialog();
    }

    [RelayCommand]
    private async Task BrowseFileAsync()
    {
        var filter = _localization.Get("Import.FileFilter");
        var path = _fileDialog.OpenFileDialog(filter);
        if (string.IsNullOrWhiteSpace(path))
            return;

        SourceFilePath = path;
        SourceFileName = Path.GetFileName(path);
        FileLoadError = string.Empty;

        var readRes = await _tableReader.ReadTableAsync(path);
        if (readRes.IsFailure || readRes.Value is null)
        {
            FileLoadError = readRes.Error ?? _localization.Get("Import.ErrorReadingFile");
            LoadedTableData = null;
            TotalFileRows = 0;
            UpdateFileLoadedSummary();
            OnPropertyChanged(nameof(CanProceedToStep2));
            return;
        }

        LoadedTableData = readRes.Value;
        TotalFileRows = LoadedTableData.TotalRows;
        UpdateFileLoadedSummary();
        OnPropertyChanged(nameof(CanProceedToStep2));
    }

    [RelayCommand]
    private void ProceedToStep2()
    {
        if (!CanProceedToStep2 || SelectedType is null || LoadedTableData is null)
            return;

        // Build source columns list
        AvailableSourceColumns.Clear();
        AvailableSourceColumns.Add(_localization.Get("Import.NoColumnSource"));
        foreach (var col in LoadedTableData.Columns)
            AvailableSourceColumns.Add(col);

        // Build field mappings for selected type
        FieldMappings.Clear();

        // 1. System Barcode
        var barcodeField = SelectedType.Fields.FirstOrDefault(f => string.Equals(f.Key, "barcode", StringComparison.OrdinalIgnoreCase));
        var barcodeLabel = !string.IsNullOrWhiteSpace(barcodeField?.DisplayName) ? barcodeField.DisplayName! : _localization.GetFieldLabel("barcode");
        var barcodeMap = new ImportFieldMappingViewModel("barcode", barcodeLabel, isSystemField: true, isRequired: true);
        AutoMatchColumn(barcodeMap, LoadedTableData.Columns, ["ean", "barcode", "kod", "kod kreskowy", "kod_kreskowy", "sku"]);
        barcodeMap.RuleChanged += OnMappingRuleChanged;
        FieldMappings.Add(barcodeMap);

        // 2. System Name
        var nameField = SelectedType.Fields.FirstOrDefault(f => string.Equals(f.Key, "name", StringComparison.OrdinalIgnoreCase));
        var nameLabel = !string.IsNullOrWhiteSpace(nameField?.DisplayName) ? nameField.DisplayName! : _localization.GetFieldLabel("name");
        var nameMap = new ImportFieldMappingViewModel("name", nameLabel, isSystemField: true, isRequired: true);
        AutoMatchColumn(nameMap, LoadedTableData.Columns, ["nazwa", "name", "tytul", "tytuł", "produkt", "towar", "title"]);
        nameMap.RuleChanged += OnMappingRuleChanged;
        FieldMappings.Add(nameMap);

        // 3. Template custom fields (excluding system fields barcode & name which are already added above)
        foreach (var field in SelectedType.Fields.Where(f =>
            !string.Equals(f.Key, "barcode", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(f.Key, "name", StringComparison.OrdinalIgnoreCase)))
        {
            var isTemplateManaged = field.Role is LabelFieldRole.TypeConstant or LabelFieldRole.Dynamic;
            var summaryValue = field.Role == LabelFieldRole.Dynamic
                ? _localization.Get("Import.FieldDynamicNotice")
                : (field.DefaultValue ?? string.Empty);
            var typeConstantBanner = isTemplateManaged
                ? _localization.Get("Import.TypeConstantInfo", summaryValue)
                : string.Empty;

            var fieldMap = new ImportFieldMappingViewModel(
                field.Key,
                !string.IsNullOrWhiteSpace(field.DisplayName) ? field.DisplayName : _localization.GetFieldLabel(field.Key),
                isSystemField: false,
                isRequired: false,
                isTypeConstant: isTemplateManaged,
                constantValue: summaryValue,
                typeConstantBanner: typeConstantBanner);

            if (!isTemplateManaged)
            {
                AutoMatchColumn(fieldMap, LoadedTableData.Columns, [field.Key, field.DisplayName]);
            }
            else
            {
                fieldMap.SelectedSourceColumn = _localization.Get("Import.NoColumnSource");
            }

            fieldMap.RuleChanged += OnMappingRuleChanged;
            FieldMappings.Add(fieldMap);
        }

        CurrentStep = 2;
        NotifyStepChanged();
        RecomputeLivePreview();
    }

    private static void AutoMatchColumn(ImportFieldMappingViewModel map, IReadOnlyList<string> columns, string[] candidates)
    {
        foreach (var col in columns)
        {
            var cleanCol = col.Trim();
            foreach (var candidate in candidates)
            {
                if (string.Equals(cleanCol, candidate, StringComparison.OrdinalIgnoreCase) ||
                    cleanCol.Contains(candidate, StringComparison.OrdinalIgnoreCase))
                {
                    map.SelectedSourceColumn = col;
                    return;
                }
            }
        }
    }

    private void OnMappingRuleChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(HasValidMappings));
        OnPropertyChanged(nameof(ChromePrimaryEnabled));
        RecomputeLivePreview();
    }

    private void RecomputeLivePreview()
    {
        PreviewRows.Clear();
        if (LoadedTableData is null || LoadedTableData.Rows.Count == 0)
            return;

        var sampleRows = LoadedTableData.Rows.Take(5).ToList();
        var barcodeMap = FieldMappings.FirstOrDefault(m => m.TargetFieldKey == "barcode");
        var nameMap = FieldMappings.FirstOrDefault(m => m.TargetFieldKey == "name");
        var customMaps = FieldMappings.Where(m => m.TargetFieldKey != "barcode" && m.TargetFieldKey != "name").ToList();

        for (var i = 0; i < sampleRows.Count; i++)
        {
            var rowDict = sampleRows[i];
            var rowNumber = i + 1;

            var rawBarcode = GetVal(rowDict, barcodeMap?.SelectedSourceColumn);
            var extractedBarcode = barcodeMap is not null ? _extractionEngine.Extract(rawBarcode, barcodeMap.ToMapping().Rule) : rawBarcode;
            var isBarcodeValid = _barcodeService.Normalize(extractedBarcode).IsSuccess && !string.IsNullOrWhiteSpace(extractedBarcode);

            var rawName = GetVal(rowDict, nameMap?.SelectedSourceColumn);
            var extractedName = nameMap is not null ? _extractionEngine.Extract(rawName, nameMap.ToMapping().Rule) : rawName;
            var isNameValid = !string.IsNullOrWhiteSpace(extractedName);

            var customSb = new StringBuilder();
            var allFields = new List<ImportPreviewFieldDetail>();

            // Add Barcode (System)
            allFields.Add(new ImportPreviewFieldDetail
            {
                FieldName = barcodeMap?.TargetFieldDisplayName ?? _localization.GetFieldLabel("barcode"),
                FieldKey = "barcode",
                Value = string.IsNullOrWhiteSpace(extractedBarcode) ? _localization.Get("Import.EmptyValue") : extractedBarcode,
                SourceInfo = FormatSourceInfo(barcodeMap),
                IsSystem = true
            });

            // Add Name (System)
            allFields.Add(new ImportPreviewFieldDetail
            {
                FieldName = nameMap?.TargetFieldDisplayName ?? _localization.GetFieldLabel("name"),
                FieldKey = "name",
                Value = string.IsNullOrWhiteSpace(extractedName) ? _localization.Get("Import.EmptyValue") : extractedName,
                SourceInfo = FormatSourceInfo(nameMap),
                IsSystem = true
            });

            // Add Custom / Additional fields
            foreach (var cm in customMaps)
            {
                if (cm.IsTypeConstant)
                {
                    if (!string.IsNullOrWhiteSpace(cm.ConstantValue))
                    {
                        if (customSb.Length > 0) customSb.Append(" | ");
                        customSb.Append($"{cm.TargetFieldDisplayName}: {cm.ConstantValue} {_localization.Get("Import.ConstantSummarySuffix")}");
                    }

                    allFields.Add(new ImportPreviewFieldDetail
                    {
                        FieldName = cm.TargetFieldDisplayName,
                        FieldKey = cm.TargetFieldKey,
                        Value = string.IsNullOrWhiteSpace(cm.ConstantValue) ? _localization.Get("Import.EmptyConstant") : cm.ConstantValue,
                        SourceInfo = _localization.Get("Import.SourceTemplateConstant"),
                        IsConstant = true
                    });
                    continue;
                }

                var rawCustom = GetVal(rowDict, cm.SelectedSourceColumn);
                var val = _extractionEngine.Extract(rawCustom, cm.ToMapping().Rule);
                if (!string.IsNullOrWhiteSpace(val))
                {
                    if (customSb.Length > 0) customSb.Append(" | ");
                    customSb.Append($"{cm.TargetFieldDisplayName}: {val}");
                }

                allFields.Add(new ImportPreviewFieldDetail
                {
                    FieldName = cm.TargetFieldDisplayName,
                    FieldKey = cm.TargetFieldKey,
                    Value = string.IsNullOrWhiteSpace(val) ? _localization.Get("Import.EmptyConstant") : val,
                    SourceInfo = FormatSourceInfo(cm)
                });
            }

            var statusText = (isBarcodeValid && isNameValid) ? _localization.Get("Import.StatusValid") : _localization.Get("Import.StatusInvalid");

            PreviewRows.Add(new ImportPreviewRowViewModel
            {
                RowNumber = rowNumber,
                BarcodePreview = extractedBarcode,
                NamePreview = extractedName,
                IsBarcodeValid = isBarcodeValid,
                IsNameValid = isNameValid,
                AllFields = allFields,
                CustomFieldsSummary = customSb.ToString(),
                StatusText = statusText
            });
        }
    }

    private string FormatSourceInfo(ImportFieldMappingViewModel? map)
    {
        if (map is null)
            return _localization.Get("Import.SourceUnassigned");
        if (map.IsTypeConstant)
            return _localization.Get("Import.SourceTemplateConstant");
        if (map.ShowFixedValue)
            return _localization.Get("Import.SourceFixedValue", map.FallbackValue);
        if (!string.IsNullOrWhiteSpace(map.SelectedSourceColumn) &&
            !string.Equals(map.SelectedSourceColumn, _localization.Get("Import.NoColumnSource"), StringComparison.Ordinal))
            return _localization.Get("Import.SourceColumnInfo", map.SelectedSourceColumn);
        return _localization.Get("Import.SourceUnassigned");
    }

    [RelayCommand]
    private void ShowRowDetails(ImportPreviewRowViewModel? row)
    {
        if (row is null) return;
        SelectedPreviewRowForDetails = row;
        PreviewDetailsTitle = _localization.Get("Import.PreviewDetailsTitleFormat", row.RowNumber);
        IsPreviewDetailsOpen = true;
    }

    [RelayCommand]
    private void ClosePreviewDetails()
    {
        IsPreviewDetailsOpen = false;
        SelectedPreviewRowForDetails = null;
    }

    private static string GetVal(IReadOnlyDictionary<string, string> row, string? col)
    {
        if (string.IsNullOrWhiteSpace(col)) return string.Empty;
        return row.TryGetValue(col, out var v) ? v : string.Empty;
    }

    [RelayCommand]
    private async Task StartImportAsync()
    {
        if (SelectedType is null || LoadedTableData is null || !HasValidMappings)
            return;

        CurrentStep = 3;
        NotifyStepChanged();
        IsImporting = true;
        ImportProgressPercentage = 0;
        ImportProgressText = _localization.Get("Import.ProgressPreparing");
        LogRows.Clear();
        Summary = null;

        _importCts = new CancellationTokenSource();
        var mappings = FieldMappings.Select(m => m.ToMapping()).ToList();

        var progress = new Progress<ImportProgressInfo>(p =>
        {
            ImportProgressPercentage = p.ProgressPercentage;
            ImportProgressText = _localization.Get("Import.ProgressRunning", p.CurrentRow, p.TotalRows, (int)p.ProgressPercentage, p.CurrentItemName);
        });

        try
        {
            var summary = await _importService.ExecuteImportAsync(
                SelectedType.Id,
                LoadedTableData,
                mappings,
                SelectedDuplicateStrategy,
                progress,
                _importCts.Token);

            Summary = summary;
            foreach (var r in summary.RowResults)
                LogRows.Add(r);

            StatusMessage = _localization.Get("Import.CompletedMessage", summary.ImportedCount, summary.UpdatedCount, summary.ErrorCount);
            IsStatusError = summary.ErrorCount > 0;
        }
        catch (OperationCanceledException)
        {
            StatusMessage = _localization.Get("Import.CanceledMessage");
            IsStatusError = true;
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            IsStatusError = true;
        }
        finally
        {
            IsImporting = false;
            _importCts?.Dispose();
            _importCts = null;
        }
    }

    [RelayCommand]
    private void CancelImport()
    {
        _importCts?.Cancel();
    }

    [RelayCommand]
    private void GoBack()
    {
        if (CurrentStep > 1 && !IsImporting)
        {
            CurrentStep--;
            NotifyStepChanged();
        }
    }

    [RelayCommand]
    private void NavigateToLabels()
    {
        _navigation.Navigate("Manage");
    }

    [RelayCommand]
    private void ExportErrorReport()
    {
        if (Summary is null || LogRows.Count == 0)
            return;

        var savePath = _fileDialog.SaveFileDialog(
            _localization.Get("Import.ExportLogDefaultName"),
            _localization.Get("Import.ExportLogFilter"));
        if (string.IsNullOrWhiteSpace(savePath))
            return;

        var sb = new StringBuilder();
        sb.AppendLine(_localization.Get("Import.ExportLogHeader", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
        sb.AppendLine(_localization.Get("Import.ExportLogFileLine", SourceFileName));
        sb.AppendLine(_localization.Get("Import.ExportLogTemplateLine", SelectedType?.Name ?? string.Empty, SelectedType?.Id ?? string.Empty));
        sb.AppendLine(_localization.Get(
            "Import.ExportLogSummaryLine",
            Summary.ImportedCount,
            Summary.UpdatedCount,
            Summary.SkippedCount,
            Summary.ErrorCount));
        sb.AppendLine(new string('-', 60));
        sb.AppendLine(_localization.Get("Import.ExportLogColumnHeader"));

        foreach (var r in LogRows)
        {
            var status = r.Success
                ? (r.Updated
                    ? _localization.Get("Import.ExportStatusUpdated")
                    : (r.Skipped
                        ? _localization.Get("Import.ExportStatusSkipped")
                        : _localization.Get("Import.ExportStatusAdded")))
                : _localization.Get("Import.ExportStatusError");
            sb.AppendLine($"{r.RowNumber} | {r.Barcode} | {r.Name} | {status} | {r.ErrorMessage ?? _localization.Get("Import.ExportStatusOk")}");
        }

        File.WriteAllText(savePath, sb.ToString(), Encoding.UTF8);
    }

    private void NotifyStepChanged()
    {
        OnPropertyChanged(nameof(CurrentStep));
        OnPropertyChanged(nameof(IsStep1));
        OnPropertyChanged(nameof(IsStep2));
        OnPropertyChanged(nameof(IsStep3));
        OnPropertyChanged(nameof(ChromeDescription));
        OnPropertyChanged(nameof(ShowChromeBack));
        OnPropertyChanged(nameof(ShowChromePrimary));
        OnPropertyChanged(nameof(ChromePrimaryEnabled));
    }

    private void UpdateFileLoadedSummary()
    {
        FileLoadedSummaryText = LoadedTableData is null
            ? string.Empty
            : _localization.Get("Import.FileLoadedSummary", SourceFileName, TotalFileRows);
    }

    public void RefreshLabels()
    {
        WizardTitle = _localization.Get("Import.WizardTitle");
        WizardDescription = _localization.Get("Import.WizardDescription");
        TutorialButtonLabel = _localization.Get("Import.TutorialButton");
        Step1ChooseTemplateLabel = _localization.Get("Import.Step1ChooseTemplate");
        Step1ChooseFileLabel = _localization.Get("Import.Step1ChooseFile");
        BrowseButtonLabel = _localization.Get("Import.Browse");
        ProceedToMappingLabel = _localization.Get("Import.ProceedToMapping");
        TemplateLabel = _localization.Get("Import.TemplateLabel");
        FileLabel = _localization.Get("Import.FileLabel");
        DuplicatePolicyShortLabel = _localization.Get("Import.DuplicatePolicyShort");
        GuideTitle = _localization.Get("Import.GuideTitle");
        GuideBody = _localization.Get("Import.GuideBody");
        SeeExamplesButtonLabel = _localization.Get("Import.SeeExamplesButton");
        MappingTitle = _localization.Get("Import.MappingTitle");
        SourceColumnHeader = _localization.Get("Import.SourceColumn");
        RuleTransformHeader = _localization.Get("Import.RuleTransformHeader");
        ParamsHeader = _localization.Get("Import.ParamsHeader");
        SystemFieldBadge = _localization.Get("Import.SystemFieldBadge");
        TypeConstantBadge = _localization.Get("Import.TypeConstantBadge");
        LivePreviewTitleStep2 = _localization.Get("Import.LivePreviewTitleStep2");
        ColPreviewRow = _localization.Get("Import.PreviewRow");
        ColPreviewBarcode = _localization.Get("Import.PreviewBarcode");
        ColPreviewName = _localization.Get("Import.PreviewName");
        ColPreviewAllFields = _localization.Get("Import.PreviewAllFields");
        ViewFieldsButtonLabel = _localization.Get("Import.ViewFieldsButton");
        ColPreviewStatus = _localization.Get("Import.PreviewStatus");
        ImportingTitle = _localization.Get("Import.ImportingTitle");
        CancelImportLabel = _localization.Get("Import.CancelButton");
        SummaryTitle = _localization.Get("Import.SummaryTitle");
        SummaryImportedShort = _localization.Get("Import.SummaryImportedShort");
        SummaryUpdatedShort = _localization.Get("Import.SummaryUpdatedShort");
        SummarySkippedShort = _localization.Get("Import.SummarySkippedShort");
        SummaryErrorsShort = _localization.Get("Import.SummaryErrorsShort");
        ImportAnotherLabel = _localization.Get("Import.ImportAnotherButton");
        ExportLogLabel = _localization.Get("Import.ExportLogButton");
        GoToLabelsLabel = _localization.Get("Import.GoToLabelsButton");
        LogTableTitleStep3 = _localization.Get("Import.LogTableTitleStep3");
        ColLogRow = _localization.Get("Import.LogColRow");
        ColLogBarcode = _localization.Get("Import.LogColBarcode");
        ColLogName = _localization.Get("Import.LogColName");
        ColLogStatus = _localization.Get("Import.LogColStatus");
        PreviewDetailsSubtitle = _localization.Get("Import.PreviewDetailsSubtitle");
        CloseButtonLabel = _localization.Get("Import.CloseButton");
        FixedValueLabel = _localization.Get("Import.FixedValueLabel");
        FixedValueTooltip = _localization.Get("Import.FixedValueTooltip");
        FixedValueExamplePlaceholder = _localization.Get("Import.FixedValueExamplePlaceholder");
        StartMarkerTooltip = _localization.Get("Import.StartMarkerTooltip");
        StartMarkerExamplePlaceholder = _localization.Get("Import.StartMarkerExamplePlaceholder");
        EndMarkerToLabel = _localization.Get("Import.EndMarkerToLabel");
        EndMarkerTooltip = _localization.Get("Import.EndMarkerTooltip");
        EndMarkerExamplePlaceholder = _localization.Get("Import.EndMarkerExamplePlaceholder");
        PrefixTooltip = _localization.Get("Import.PrefixTooltip");
        PrefixExamplePlaceholder = _localization.Get("Import.PrefixExamplePlaceholder");
        WordCountLabel = _localization.Get("Import.WordCountLabel");
        WordCountTooltip = _localization.Get("Import.WordCountTooltip");
        RegexTooltip = _localization.Get("Import.RegexTooltip");
        RegexPlaceholder = _localization.Get("Import.RegexPlaceholder");
        WhenEmptyLabel = _localization.Get("Import.WhenEmptyLabel");
        FallbackTooltip = _localization.Get("Import.FallbackTooltip");
        FallbackExamplePlaceholder = _localization.Get("Import.FallbackExamplePlaceholder");
        UpdateFileLoadedSummary();
        if (SelectedPreviewRowForDetails is not null)
            PreviewDetailsTitle = _localization.Get("Import.PreviewDetailsTitleFormat", SelectedPreviewRowForDetails.RowNumber);

        RuleTypeOptions.Clear();
        RuleTypeOptions.Add(new RuleTypeOption(ExtractionRuleType.EntireValue, _localization.Get("Import.RuleEntireValue")));
        RuleTypeOptions.Add(new RuleTypeOption(ExtractionRuleType.FixedValue, _localization.Get("Import.RuleFixedValue")));
        RuleTypeOptions.Add(new RuleTypeOption(ExtractionRuleType.AfterText, _localization.Get("Import.RuleAfterText")));
        RuleTypeOptions.Add(new RuleTypeOption(ExtractionRuleType.BetweenTexts, _localization.Get("Import.RuleBetweenTexts")));
        RuleTypeOptions.Add(new RuleTypeOption(ExtractionRuleType.RemovePrefix, _localization.Get("Import.RuleRemovePrefix")));
        RuleTypeOptions.Add(new RuleTypeOption(ExtractionRuleType.WordSlice, _localization.Get("Import.RuleWordSlice")));
        RuleTypeOptions.Add(new RuleTypeOption(ExtractionRuleType.Regex, _localization.Get("Import.RuleRegex")));

        DuplicateStrategies.Clear();
        DuplicateStrategies.Add(new DuplicateStrategyOption(DuplicateStrategy.Update, _localization.Get("Import.DuplicateUpdate")));
        DuplicateStrategies.Add(new DuplicateStrategyOption(DuplicateStrategy.Skip, _localization.Get("Import.DuplicateSkip")));
        DuplicateStrategies.Add(new DuplicateStrategyOption(DuplicateStrategy.Error, _localization.Get("Import.DuplicateError")));

        OnPropertyChanged(nameof(ChromeTitle));
        OnPropertyChanged(nameof(ChromeDescription));
        OnPropertyChanged(nameof(ChromeBackLabel));
        OnPropertyChanged(nameof(ChromePrimaryLabel));

        if (CurrentStep == 2)
            RecomputeLivePreview();
    }
}
