using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.ViewModels;

public partial class SettingsViewModel : ObservableObject, IPageChrome
{
    private readonly ISettingsStore _settingsStore;
    private readonly IPrinterService _printer;
    private readonly IThemeService _theme;
    private readonly ILocalizationService _localization;
    private readonly IPrintHistoryRepository _history;
    private readonly ILabelPdfExportService _visualRenderer;
    private readonly IAppLog _log;
    private readonly HelpViewModel _help;
    private readonly INavigationService _navigation;
    private readonly IConfirmationDialogService _confirmation;
    private bool _suppressSizeSelection;
    private List<LabelSize> _customSizes = [];

    public SettingsViewModel(
        ISettingsStore settingsStore,
        IPrinterService printer,
        IThemeService theme,
        ILocalizationService localization,
        IPrintHistoryRepository history,
        ILabelPdfExportService visualRenderer,
        IAppLog log,
        HelpViewModel help,
        INavigationService navigation,
        IConfirmationDialogService? confirmation = null)
    {
        _settingsStore = settingsStore;
        _printer = printer;
        _theme = theme;
        _localization = localization;
        _history = history;
        _visualRenderer = visualRenderer;
        _log = log;
        _help = help;
        _navigation = navigation;
        _confirmation = confirmation ?? new ConfirmationDialogService(localization);
        _localization.LanguageChanged += (_, _) =>
        {
            RefreshLabels();
            RebuildSizeOptions(keepSelection: true);
        };
        Reload();
        RefreshLabels();
    }

    public ObservableCollection<string> Printers { get; } = [];
    public ObservableCollection<LabelSizeOption> SizeOptions { get; } = [];
    public Array ThemeModes => Enum.GetValues(typeof(AppThemeMode));
    public Array StorageModes => Enum.GetValues(typeof(StorageMode));
    public string[] Languages { get; } = ["en", "pl"];
    public ObservableCollection<BarcodeInputModeOption> InputModeOptions { get; } = [];

    [ObservableProperty] private string? _printerName;
    [ObservableProperty] private double _widthMm = 100;
    [ObservableProperty] private double _heightMm = 100;
    [ObservableProperty] private int _dpi = 203;
    [ObservableProperty] private AppThemeMode _themeMode = AppThemeMode.Auto;
    [ObservableProperty] private string _language = "en";
    [ObservableProperty] private int _historyRetentionDays = 90;
    [ObservableProperty] private StorageMode _storageMode = StorageMode.LocalFiles;
    [ObservableProperty] private int _defaultCopies = 1;
    [ObservableProperty] private BarcodeInputModeOption? _selectedInputMode;
    [ObservableProperty] private int _autoThemeLightStartHour = 6;
    [ObservableProperty] private int _autoThemeLightEndHour = 18;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _isStatusError;
    [ObservableProperty] private string _dataFolder = string.Empty;
    [ObservableProperty] private LabelSizeOption? _selectedSizeOption;
    [ObservableProperty] private bool _isCustomSize;
    [ObservableProperty] private string _pageTitle = string.Empty;
    [ObservableProperty] private string _printerLabel = string.Empty;
    [ObservableProperty] private string _labelSizeLabel = string.Empty;
    [ObservableProperty] private string _labelSizePresetLabel = string.Empty;
    [ObservableProperty] private string _customSizeHint = string.Empty;
    [ObservableProperty] private string _addCustomSizeLabel = string.Empty;
    [ObservableProperty] private string _removeCustomSizeLabel = string.Empty;
    [ObservableProperty] private string _dpiLabel = string.Empty;
    [ObservableProperty] private string _themeLabel = string.Empty;
    [ObservableProperty] private string _autoThemeHoursLabel = string.Empty;
    [ObservableProperty] private string _autoThemeToLabel = string.Empty;
    [ObservableProperty] private string _languageLabel = string.Empty;
    [ObservableProperty] private string _copiesLabel = string.Empty;
    [ObservableProperty] private string _retentionLabel = string.Empty;
    [ObservableProperty] private string _storageLabel = string.Empty;
    [ObservableProperty] private string _storageLocalLabel = string.Empty;
    [ObservableProperty] private string _storageDatabaseSoonLabel = string.Empty;
    [ObservableProperty] private string _storageDatabaseHint = string.Empty;
    [ObservableProperty] private string _dataFolderLabel = string.Empty;
    [ObservableProperty] private string _saveLabel = string.Empty;
    [ObservableProperty] private string _testPrintLabel = string.Empty;
    [ObservableProperty] private string _cleanupHistoryLabel = string.Empty;
    [ObservableProperty] private string _aboutLabel = string.Empty;
    [ObservableProperty] private string _versionText = string.Empty;
    [ObservableProperty] private string _aboutHint = string.Empty;
    [ObservableProperty] private string _whatsNewLabel = string.Empty;
    [ObservableProperty] private string _openSecurityLabel = string.Empty;
    [ObservableProperty] private string _openLicenseLabel = string.Empty;
    [ObservableProperty] private string _licenseLabel = string.Empty;
    [ObservableProperty] private string _licenseName = string.Empty;
    [ObservableProperty] private string _authorLabel = string.Empty;
    [ObservableProperty] private string _authorName = string.Empty;
    [ObservableProperty] private string _contactLabel = string.Empty;
    [ObservableProperty] private string _contactEmail = string.Empty;
    [ObservableProperty] private string _gitHubLabel = string.Empty;
    [ObservableProperty] private string _gitHubUrl = "https://github.com/mateuszgadomski/LabelDesk";
    [ObservableProperty] private string _barcodeInputModeLabel = string.Empty;
    [ObservableProperty] private string _tabPrinterLabel = string.Empty;
    [ObservableProperty] private string _tabAppearanceLabel = string.Empty;
    [ObservableProperty] private string _tabInputLabel = string.Empty;
    [ObservableProperty] private string _tabDataLabel = string.Empty;
    [ObservableProperty] private string _settingsGuideTitle = string.Empty;
    [ObservableProperty] private string _settingsGuideStepOneBadge = string.Empty;
    [ObservableProperty] private string _settingsGuideStepTwoBadge = string.Empty;
    [ObservableProperty] private string _settingsGuideStepThreeBadge = string.Empty;
    [ObservableProperty] private string _settingsGuideStepOne = string.Empty;
    [ObservableProperty] private string _settingsGuideStepTwo = string.Empty;
    [ObservableProperty] private string _settingsGuideStepThree = string.Empty;
    [ObservableProperty] private string _selectedTab = "Printer";

    [ObservableProperty] private bool _hasSelectedPrinter;
    [ObservableProperty] private string _printerTechInfoTitle = string.Empty;
    [ObservableProperty] private string _detectedEngineBadge = string.Empty;
    [ObservableProperty] private string _detectedEngineDescription = string.Empty;
    [ObservableProperty] private string _techEngineLabel = string.Empty;
    [ObservableProperty] private string _techEngineValue = string.Empty;
    [ObservableProperty] private string _techStatusLabel = string.Empty;
    [ObservableProperty] private string _techStatusValue = string.Empty;
    [ObservableProperty] private string _techActiveSizeLabel = string.Empty;
    [ObservableProperty] private string _techActiveSizeValue = string.Empty;

    public bool IsDatabaseEnabled => false;
    public bool CanRemoveCustomSize => SelectedSizeOption?.IsUserDefined == true;
    public bool IsPrinterTab => SelectedTab == "Printer";
    public bool IsAppearanceTab => SelectedTab == "Appearance";
    public bool IsInputTab => SelectedTab == "Input";
    public bool IsDataTab => SelectedTab == "Data";

    public string ChromeTitle => PageTitle;
    public string ChromeDescription => string.Empty;
    public bool ShowChromeBack => false;
    public string ChromeBackLabel => string.Empty;
    public ICommand? ChromeBackCommand => null;
    public bool ShowChromePrimary => true;
    public string ChromePrimaryLabel => SaveLabel;
    public ICommand? ChromePrimaryCommand => SaveCommand;
    public bool ChromePrimaryEnabled => true;
    public string ChromePrimaryHint => string.Empty;
    public bool ShowChromeSecondary => IsPrinterTab || IsDataTab;
    public string ChromeSecondaryLabel => IsDataTab ? CleanupHistoryLabel : TestPrintLabel;
    public ICommand? ChromeSecondaryCommand => IsDataTab ? CleanupHistoryCommand : TestPrintCommand;
    public bool ShowChromeTertiary => false;
    public string ChromeTertiaryLabel => string.Empty;
    public ICommand? ChromeTertiaryCommand => null;
    public string ChromeStatusMessage => StatusMessage;
    public bool ChromeIsStatusError => IsStatusError;

    private void SetStatus(string message, bool isError = false)
    {
        IsStatusError = isError;
        StatusMessage = message;
    }

    partial void OnSelectedTabChanged(string value)
    {
        OnPropertyChanged(nameof(IsPrinterTab));
        OnPropertyChanged(nameof(IsAppearanceTab));
        OnPropertyChanged(nameof(IsInputTab));
        OnPropertyChanged(nameof(IsDataTab));
        RefreshStepGuide();
    }

    public void RefreshLabels()
    {
        PageTitle = _localization.Get("Settings.Title");
        PrinterLabel = _localization.Get("Settings.Printer");
        LabelSizeLabel = _localization.Get("Settings.LabelSize");
        LabelSizePresetLabel = _localization.Get("Settings.LabelSizePreset");
        CustomSizeHint = _localization.Get("Settings.CustomSizeHint");
        AddCustomSizeLabel = _localization.Get("Settings.AddCustomSize");
        RemoveCustomSizeLabel = _localization.Get("Settings.RemoveCustomSize");
        DpiLabel = _localization.Get("Settings.Dpi");
        ThemeLabel = _localization.Get("Settings.Theme");
        AutoThemeHoursLabel = _localization.Get("Settings.AutoThemeHours");
        AutoThemeToLabel = _localization.Get("Settings.AutoThemeTo");
        LanguageLabel = _localization.Get("Settings.Language");
        CopiesLabel = _localization.Get("Settings.Copies");
        RetentionLabel = _localization.Get("Settings.Retention");
        StorageLabel = _localization.Get("Settings.Storage");
        StorageLocalLabel = _localization.Get("Settings.StorageLocal");
        StorageDatabaseSoonLabel = _localization.Get("Settings.StorageDatabaseSoon");
        StorageDatabaseHint = _localization.Get("Settings.StorageDatabaseHint");
        DataFolderLabel = _localization.Get("Settings.DataFolder");
        SaveLabel = _localization.Get("Settings.Save");
        TestPrintLabel = _localization.Get("Settings.TestPrint");
        CleanupHistoryLabel = _localization.Get("Settings.CleanupHistory");
        AboutLabel = _localization.Get("Settings.About");
        VersionText = _localization.Get("Settings.Version", AppVersion.Display);
        AboutHint = _localization.Get("Settings.AboutHint");
        WhatsNewLabel = _localization.Get("Settings.WhatsNew");
        OpenSecurityLabel = _localization.Get("Settings.OpenSecurity");
        OpenLicenseLabel = _localization.Get("Settings.OpenLicense");
        LicenseLabel = _localization.Get("Settings.License");
        LicenseName = _localization.Get("Settings.LicenseName");
        AuthorLabel = _localization.Get("Settings.Author");
        AuthorName = _localization.Get("Settings.AuthorName");
        ContactLabel = _localization.Get("Settings.Contact");
        ContactEmail = _localization.Get("Settings.ContactEmail");
        GitHubLabel = _localization.Get("Settings.GitHub");
        GitHubUrl = _localization.Get("Settings.GitHubUrl");
        BarcodeInputModeLabel = _localization.Get("Settings.BarcodeInputMode");
        TabPrinterLabel = _localization.Get("Settings.Tab.Printer");
        TabAppearanceLabel = _localization.Get("Settings.Tab.Appearance");
        TabInputLabel = _localization.Get("Settings.Tab.Input");
        TabDataLabel = _localization.Get("Settings.Tab.Data");
        SettingsGuideStepOneBadge = _localization.Get("Settings.Guide.StepOneBadge");
        SettingsGuideStepTwoBadge = _localization.Get("Settings.Guide.StepTwoBadge");
        SettingsGuideStepThreeBadge = _localization.Get("Settings.Guide.StepThreeBadge");
        PrinterTechInfoTitle = _localization.Get("Settings.PrinterTechInfoTitle");
        TechEngineLabel = _localization.Get("Settings.TechEngine");
        TechStatusLabel = _localization.Get("Settings.TechStatus");
        TechActiveSizeLabel = _localization.Get("Settings.TechActiveSize");
        RefreshStepGuide();
        RebuildInputModeOptions(keepSelection: true);
        RefreshPrinterTechInfo();
    }

    private void RefreshStepGuide()
    {
        if (IsAppearanceTab)
        {
            SettingsGuideTitle = _localization.Get("Settings.Guide.Appearance.Title");
            SettingsGuideStepOne = _localization.Get("Settings.Guide.Appearance.StepOne");
            SettingsGuideStepTwo = _localization.Get("Settings.Guide.Appearance.StepTwo");
            SettingsGuideStepThree = _localization.Get("Settings.Guide.Appearance.StepThree");
            return;
        }

        if (IsInputTab)
        {
            SettingsGuideTitle = _localization.Get("Settings.Guide.Input.Title");
            SettingsGuideStepOne = _localization.Get("Settings.Guide.Input.StepOne");
            SettingsGuideStepTwo = _localization.Get("Settings.Guide.Input.StepTwo");
            SettingsGuideStepThree = _localization.Get("Settings.Guide.Input.StepThree");
            return;
        }

        if (IsDataTab)
        {
            SettingsGuideTitle = _localization.Get("Settings.Guide.Data.Title");
            SettingsGuideStepOne = _localization.Get("Settings.Guide.Data.StepOne");
            SettingsGuideStepTwo = _localization.Get("Settings.Guide.Data.StepTwo");
            SettingsGuideStepThree = _localization.Get("Settings.Guide.Data.StepThree");
            return;
        }

        SettingsGuideTitle = _localization.Get("Settings.Guide.Printer.Title");
        SettingsGuideStepOne = _localization.Get("Settings.Guide.Printer.StepOne");
        SettingsGuideStepTwo = _localization.Get("Settings.Guide.Printer.StepTwo");
        SettingsGuideStepThree = _localization.Get("Settings.Guide.Printer.StepThree");
    }

    [RelayCommand]
    private void SelectTab(string? tab)
    {
        if (string.IsNullOrWhiteSpace(tab))
            return;

        // Legacy tab ids from older builds / deep links.
        if (string.Equals(tab, "Label", StringComparison.OrdinalIgnoreCase)
            || string.Equals(tab, "About", StringComparison.OrdinalIgnoreCase))
            tab = "Printer";

        SelectedTab = tab;
    }

    private void RebuildInputModeOptions(bool keepSelection)
    {
        var previous = SelectedInputMode?.Mode ?? BarcodeInputMode.Scanner;
        InputModeOptions.Clear();
        InputModeOptions.Add(new BarcodeInputModeOption(BarcodeInputMode.Scanner, _localization.Get("Settings.InputScanner")));
        InputModeOptions.Add(new BarcodeInputModeOption(BarcodeInputMode.Keyboard, _localization.Get("Settings.InputKeyboard")));
        SelectedInputMode = InputModeOptions.FirstOrDefault(o => o.Mode == previous) ?? InputModeOptions.FirstOrDefault();
        if (!keepSelection)
            SelectedInputMode = InputModeOptions.FirstOrDefault(o => o.Mode == previous) ?? InputModeOptions.First();
    }

    public void Reload()
    {
        var settings = _settingsStore.Load();
        Printers.Clear();
        foreach (var printer in _printer.GetInstalledPrinters())
            Printers.Add(printer);

        PrinterName = settings.PrinterName;
        WidthMm = settings.LabelSize.WidthMm;
        HeightMm = settings.LabelSize.HeightMm;
        Dpi = settings.LabelSize.Dpi;
        ThemeMode = settings.ThemeMode;
        Language = settings.Language;
        HistoryRetentionDays = settings.HistoryRetentionDays;
        StorageMode = settings.StorageMode == StorageMode.Database ? StorageMode.LocalFiles : settings.StorageMode;
        DefaultCopies = settings.DefaultCopies;
        AutoThemeLightStartHour = settings.AutoThemeLightStartHour;
        AutoThemeLightEndHour = settings.AutoThemeLightEndHour;
        DataFolder = settings.DataFolder ?? string.Empty;
        _customSizes = settings.CustomLabelSizes
            .Where(s => s.WidthMm > 0 && s.HeightMm > 0)
            .Select(s => new LabelSize { WidthMm = s.WidthMm, HeightMm = s.HeightMm, Dpi = s.Dpi > 0 ? s.Dpi : 203 })
            .ToList();

        RefreshLabels();
        SelectedInputMode = InputModeOptions.FirstOrDefault(o => o.Mode == settings.BarcodeInputMode)
                            ?? InputModeOptions.FirstOrDefault();
        RebuildSizeOptions(keepSelection: false);
    }

    partial void OnSelectedSizeOptionChanged(LabelSizeOption? value)
    {
        OnPropertyChanged(nameof(CanRemoveCustomSize));
        if (_suppressSizeSelection || value is null)
            return;

        if (value.IsCustomChooser)
        {
            IsCustomSize = true;
            return;
        }

        IsCustomSize = value.IsUserDefined;
        WidthMm = value.WidthMm;
        HeightMm = value.HeightMm;
    }

    partial void OnPrinterNameChanged(string? value) => RefreshPrinterTechInfo();
    partial void OnDpiChanged(int value) => RefreshPrinterTechInfo();

    partial void OnWidthMmChanged(double value)
    {
        SyncSelectionFromDimensions();
        RefreshPrinterTechInfo();
    }

    partial void OnHeightMmChanged(double value)
    {
        SyncSelectionFromDimensions();
        RefreshPrinterTechInfo();
    }

    public void RefreshPrinterTechInfo()
    {
        HasSelectedPrinter = !string.IsNullOrWhiteSpace(PrinterName);
        if (!HasSelectedPrinter)
        {
            DetectedEngineBadge = string.Empty;
            DetectedEngineDescription = string.Empty;
            TechStatusValue = string.Empty;
            TechActiveSizeValue = string.Empty;
            return;
        }

        var engine = _printer.DetectEngine(PrinterName);
        if (engine == PrinterEngineType.ZplRaw)
        {
            DetectedEngineBadge = _localization.Get("Settings.EngineZplBadge");
            TechEngineValue = _localization.Get("Settings.EngineZplBadge");
            DetectedEngineDescription = _localization.Get("Settings.EngineZplDescription");
        }
        else
        {
            DetectedEngineBadge = _localization.Get("Settings.EngineStandardBadge");
            TechEngineValue = _localization.Get("Settings.EngineStandardBadge");
            DetectedEngineDescription = _localization.Get("Settings.EngineStandardDescription");
        }

        var status = _printer.GetPrinterStatus(PrinterName);
        if (!status.Exists)
            TechStatusValue = _localization.Get("Settings.TechStatusNotFound");
        else if (!status.IsOnline)
            TechStatusValue = _localization.Get("Settings.TechStatusOffline");
        else if (status.IsInError)
            TechStatusValue = _localization.Get("Settings.TechStatusError");
        else
            TechStatusValue = _localization.Get("Settings.TechStatusReady");

        TechActiveSizeValue = $"{WidthMm:0.##} × {HeightMm:0.##} mm • {Dpi} DPI";
    }

    private void SyncSelectionFromDimensions()
    {
        if (_suppressSizeSelection)
            return;

        var match = SizeOptions.FirstOrDefault(o => o.Matches(WidthMm, HeightMm));
        if (match is not null)
        {
            _suppressSizeSelection = true;
            SelectedSizeOption = match;
            IsCustomSize = match.IsUserDefined;
            _suppressSizeSelection = false;
            OnPropertyChanged(nameof(CanRemoveCustomSize));
            return;
        }

        var customChooser = SizeOptions.FirstOrDefault(o => o.IsCustomChooser);
        _suppressSizeSelection = true;
        SelectedSizeOption = customChooser;
        IsCustomSize = true;
        _suppressSizeSelection = false;
        OnPropertyChanged(nameof(CanRemoveCustomSize));
    }

    private void RebuildSizeOptions(bool keepSelection)
    {
        var previousId = SelectedSizeOption?.Id;
        var isPl = string.Equals(Language, "pl", StringComparison.OrdinalIgnoreCase);
        _suppressSizeSelection = true;
        SizeOptions.Clear();

        foreach (var preset in LabelSizeCatalog.Presets)
        {
            var prefix = preset.Category switch
            {
                LabelSizeCategory.ThermalRoll => isPl ? "[Termiczna]" : "[Thermal]",
                LabelSizeCategory.StandardSheet => isPl ? "[Epson / Arkusz]" : "[Epson / Sheet]",
                _ => string.Empty
            };
            var desc = isPl ? preset.DescriptionPl : preset.DescriptionEn;

            SizeOptions.Add(new LabelSizeOption
            {
                Id = preset.Id,
                WidthMm = preset.WidthMm,
                HeightMm = preset.HeightMm,
                Category = preset.Category,
                DisplayName = $"{prefix} {LabelSizeCatalog.FormatMm(preset.WidthMm, preset.HeightMm)} • {desc}"
            });
        }

        foreach (var custom in _customSizes)
        {
            var prefix = isPl ? "[Własny]" : "[Custom]";
            SizeOptions.Add(new LabelSizeOption
            {
                Id = LabelSizeCatalog.CustomId(custom.WidthMm, custom.HeightMm),
                WidthMm = custom.WidthMm,
                HeightMm = custom.HeightMm,
                Category = LabelSizeCategory.Custom,
                IsUserDefined = true,
                DisplayName = $"{prefix} {LabelSizeCatalog.FormatMm(custom.WidthMm, custom.HeightMm)} ★"
            });
        }

        var customPrefix = isPl ? "[Własny]" : "[Custom]";
        SizeOptions.Add(new LabelSizeOption
        {
            Id = "custom",
            IsCustomChooser = true,
            Category = LabelSizeCategory.Custom,
            DisplayName = $"{customPrefix} {_localization.Get("Settings.CustomSize")}"
        });

        LabelSizeOption? selected = null;
        if (keepSelection && previousId is not null)
            selected = SizeOptions.FirstOrDefault(o => o.Id == previousId);

        selected ??= SizeOptions.FirstOrDefault(o => o.Matches(WidthMm, HeightMm))
                     ?? SizeOptions.FirstOrDefault(o => o.IsCustomChooser);

        SelectedSizeOption = selected;
        IsCustomSize = selected?.IsCustomChooser == true || selected?.IsUserDefined == true
                       || selected is null
                       || !selected.Matches(WidthMm, HeightMm);
        if (selected is { IsCustomChooser: false })
        {
            WidthMm = selected.WidthMm;
            HeightMm = selected.HeightMm;
            IsCustomSize = selected.IsUserDefined;
        }

        _suppressSizeSelection = false;
        OnPropertyChanged(nameof(CanRemoveCustomSize));
    }

    [RelayCommand]
    private void AddCustomSize()
    {
        if (WidthMm <= 0 || HeightMm <= 0)
        {
            SetStatus(_localization.Get("Error.Generic"), isError: true);
            return;
        }

        if (_customSizes.Any(s => Math.Abs(s.WidthMm - WidthMm) < 0.05 && Math.Abs(s.HeightMm - HeightMm) < 0.05)
            || LabelSizeCatalog.BuiltIn.Any(p => Math.Abs(p.WidthMm - WidthMm) < 0.05 && Math.Abs(p.HeightMm - HeightMm) < 0.05))
        {
            SetStatus(_localization.Get("Success.Saved"));
            RebuildSizeOptions(keepSelection: true);
            return;
        }

        _customSizes.Add(new LabelSize { WidthMm = WidthMm, HeightMm = HeightMm, Dpi = Dpi });
        RebuildSizeOptions(keepSelection: false);
        SelectedSizeOption = SizeOptions.FirstOrDefault(o => o.Matches(WidthMm, HeightMm));
        SetStatus(_localization.Get("Success.Saved"));
    }

    [RelayCommand]
    private void RemoveCustomSize()
    {
        if (SelectedSizeOption is not { IsUserDefined: true })
            return;

        _customSizes.RemoveAll(s =>
            Math.Abs(s.WidthMm - SelectedSizeOption.WidthMm) < 0.05
            && Math.Abs(s.HeightMm - SelectedSizeOption.HeightMm) < 0.05);

        WidthMm = 100;
        HeightMm = 100;
        RebuildSizeOptions(keepSelection: false);
        SetStatus(_localization.Get("Success.Saved"));
    }

    [RelayCommand]
    private void Save()
    {
        var settings = _settingsStore.Load();
        settings.PrinterName = PrinterName;
        settings.LabelSize = new LabelSize { WidthMm = WidthMm, HeightMm = HeightMm, Dpi = Dpi };
        settings.CustomLabelSizes = _customSizes
            .Select(s => new LabelSize { WidthMm = s.WidthMm, HeightMm = s.HeightMm, Dpi = s.Dpi })
            .ToList();
        settings.ThemeMode = ThemeMode;
        settings.Language = Language;
        settings.HistoryRetentionDays = Math.Max(1, HistoryRetentionDays);
        settings.StorageMode = StorageMode.LocalFiles;
        settings.DefaultCopies = Math.Clamp(DefaultCopies, 1, 999);
        settings.BarcodeInputMode = SelectedInputMode?.Mode ?? BarcodeInputMode.Scanner;
        settings.AutoThemeLightStartHour = Math.Clamp(AutoThemeLightStartHour, 0, 23);
        settings.AutoThemeLightEndHour = Math.Clamp(AutoThemeLightEndHour, 0, 23);

        var result = _settingsStore.Save(settings);
        if (result.IsSuccess)
        {
            _localization.SetLanguage(settings.Language);
            _theme.Apply(settings);
            RefreshLabels();
            RebuildSizeOptions(keepSelection: true);
            _help.RefreshLabels();
            SetStatus(_localization.Get("Success.Saved"));
        }
        else
        {
            SetStatus(_localization.LocalizeMessage(result.Error), isError: true);
        }
    }

    [RelayCommand]
    private async Task TestPrintAsync()
    {
        try
        {
            Save();
            var settings = _settingsStore.Load();
            if (string.IsNullOrWhiteSpace(settings.PrinterName))
            {
                SetStatus(_localization.Get("Settings.Printer"), isError: true);
                return;
            }

            var layout = DataBootstrapper.CreateTeaLayout();
            var tea = DataBootstrapper.CreateTeaType();
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["name"] = "LabelDesk Test",
                ["composition"] = "Test print",
                ["weight"] = "100 g",
                ["expiryDate"] = DateTime.Today.AddYears(1).ToString("yyyy-MM-dd"),
                ["batchNumber"] = "TEST",
                ["producer"] = "LabelDesk",
                ["barcode"] = "5901234567893"
            };

            var fieldLabels = LabelFieldDisplay.LabelsFromFields(tea.Fields);
            var engine = _printer.DetectEngine(settings.PrinterName);
            PrintResult print;

            if (engine == PrinterEngineType.ZplRaw)
            {
                var zpl = WpfUi.Invoke(() =>
                    _visualRenderer.RenderZplGraphic(layout, settings.LabelSize, values, 1, fieldLabels));
                print = await _printer.PrintRawAsync(settings.PrinterName!, zpl);
            }
            else
            {
                print = await _printer.PrintDocumentAsync(settings.PrinterName!, layout, settings.LabelSize, values, 1, fieldLabels);
            }

            SetStatus(
                print.Success ? _localization.Get("Success.Printed") : _localization.LocalizeMessage(print.ErrorMessage),
                isError: !print.Success);
        }
        catch (Exception ex)
        {
            _log.Error("Test print failed.", ex);
            SetStatus(_localization.Get("Error.Generic"), isError: true);
        }
    }

    [RelayCommand]
    private async Task CleanupHistoryAsync()
    {
        var confirm = _confirmation.Confirm(
            _localization.Get("Dialog.ConfirmClearTitle"),
            _localization.Get("Dialog.ConfirmCleanupRetentionMessage", Math.Max(0, HistoryRetentionDays)),
            confirmButtonText: _localization.Get("Dialog.Delete"),
            isDanger: true);
        if (!confirm)
            return;

        var deleted = await _history.CleanupAsync(Math.Max(0, HistoryRetentionDays));
        SetStatus(_localization.Get("Settings.CleanupDone", deleted));
    }

    [RelayCommand]
    private void OpenWhatsNew()
    {
        _help.OpenSection(HelpSection.Changelog);
        _navigation.Navigate("Help");
    }

    [RelayCommand]
    private void OpenSecurity()
    {
        _help.OpenSection(HelpSection.Security);
        _navigation.Navigate("Help");
    }

    [RelayCommand]
    private void OpenLicense()
    {
        _help.OpenSection(HelpSection.License);
        _navigation.Navigate("Help");
    }

    [RelayCommand]
    private void OpenGitHub()
    {
        try
        {
            var url = string.IsNullOrWhiteSpace(GitHubUrl)
                ? "https://github.com/mateuszgadomski/LabelDesk"
                : GitHubUrl.Trim();
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            _log.Error("Failed to open GitHub link.", ex);
            SetStatus(_localization.Get("Error.Generic"), isError: true);
        }
    }

    [RelayCommand]
    private void OpenContactEmail()
    {
        try
        {
            var email = string.IsNullOrWhiteSpace(ContactEmail)
                ? "mateusz.gadomski.dev@gmail.com"
                : ContactEmail.Trim();
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = $"mailto:{email}",
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            _log.Error("Failed to open contact email.", ex);
            SetStatus(_localization.Get("Error.Generic"), isError: true);
        }
    }

    public void OpenPrinterLabelTab()
    {
        SelectedTab = "Printer";
        _navigation.Navigate("Settings");
    }
}

public sealed record BarcodeInputModeOption(BarcodeInputMode Mode, string DisplayName)
{
    public override string ToString() => DisplayName;
}
