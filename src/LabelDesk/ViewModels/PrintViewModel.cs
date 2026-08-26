using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.ViewModels;

public partial class PrintViewModel : ObservableObject, IPageChrome
{
    private readonly IProductRepository _products;
    private readonly IProductTypeRepository _types;
    private readonly IPrintPipelineService _pipeline;
    private readonly ISettingsStore _settings;
    private readonly ILocalizationService _localization;
    private readonly INavigationService _navigation;
    private readonly IPrinterService _printer;
    private readonly ILabelPdfExportService _visualRenderer;
    private readonly IAppLog _log;
    private readonly IGlobalKeyboardHookService _keyboardHook;
    private string _pendingBarcode = string.Empty;
    private int _focusToken;

    public PrintViewModel(
        IProductRepository products,
        IProductTypeRepository types,
        IPrintPipelineService pipeline,
        ISettingsStore settings,
        ILocalizationService localization,
        INavigationService navigation,
        IPrinterService printer,
        ILabelPdfExportService visualRenderer,
        IAppLog log,
        IGlobalKeyboardHookService keyboardHook)
    {
        _products = products;
        _types = types;
        _pipeline = pipeline;
        _settings = settings;
        _localization = localization;
        _navigation = navigation;
        _printer = printer;
        _visualRenderer = visualRenderer;
        _log = log;
        _keyboardHook = keyboardHook;

        _keyboardHook.BarcodeScanned += OnGlobalBarcodeScanned;
        _keyboardHook.ToggleCompactRequested += OnGlobalToggleCompactRequested;
        _keyboardHook.ToggleEditRequested += OnGlobalToggleEditRequested;
        _keyboardHook.AltStateChanged += OnGlobalAltStateChanged;

        Quantity = Math.Max(1, settings.Load().DefaultCopies);
        _localization.LanguageChanged += (_, _) => RefreshLabels();
        RefreshLabels();
    }

    public ObservableCollection<FieldValueItem> EditFields { get; } = [];
    public ObservableCollection<RecentPrintItem> RecentJobs { get; } = [];
    public bool HasRecentJobs => RecentJobs.Count > 0;

    [ObservableProperty] private string _scanText = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _isStatusError;
    [ObservableProperty] private bool _isEditMode;
    [ObservableProperty] private bool _isEditDialogOpen;
    [ObservableProperty] private int _quantity = 1;
    [ObservableProperty] private bool _saveToProduct;
    [ObservableProperty] private bool _saveQuantityAsDefault;
    [ObservableProperty] private string _currentProductName = string.Empty;
    [ObservableProperty] private int _requestScanFocus;
    [ObservableProperty] private string _pageTitle = string.Empty;
    [ObservableProperty] private string _scanPrompt = string.Empty;
    [ObservableProperty] private string _scanPlaceholder = string.Empty;
    [ObservableProperty] private string _editModeLabel = string.Empty;
    [ObservableProperty] private string _editModeOnLabel = string.Empty;
    [ObservableProperty] private string _editModeOffLabel = string.Empty;
    [ObservableProperty] private string _editModeActiveBadge = string.Empty;
    [ObservableProperty] private string _editModeInactiveBadge = string.Empty;
    [ObservableProperty] private string _editModeActiveHint = string.Empty;
    [ObservableProperty] private string _quantityLabel = string.Empty;
    [ObservableProperty] private string _quantityShortLabel = string.Empty;
    [ObservableProperty] private string _saveQuantityAsDefaultLabel = string.Empty;
    [ObservableProperty] private string _printLabel = string.Empty;
    [ObservableProperty] private string _cancelLabel = string.Empty;
    [ObservableProperty] private string _saveToProductLabel = string.Empty;
    [ObservableProperty] private string _recentJobsTitle = string.Empty;
    [ObservableProperty] private string _noRecentJobsText = string.Empty;
    [ObservableProperty] private string _reprintLabel = string.Empty;
    [ObservableProperty] private string _editAndReprintLabel = string.Empty;
    [ObservableProperty] private string _statusPrintingLabel = string.Empty;
    [ObservableProperty] private string _statusSuccessLabel = string.Empty;
    [ObservableProperty] private string _statusFailedLabel = string.Empty;
    [ObservableProperty] private string _statusQueuedLabel = string.Empty;
    [ObservableProperty] private string _viewAllHistoryLabel = string.Empty;
    [ObservableProperty] private string _editDialogTitle = string.Empty;
    [ObservableProperty] private string _printerName = string.Empty;
    [ObservableProperty] private bool _hasConfiguredPrinter;
    [ObservableProperty] private bool _isPrinterReady;
    [ObservableProperty] private string _printerStatusText = string.Empty;
    [ObservableProperty] private string _testPrintLabel = string.Empty;
    [ObservableProperty] private string _openSettingsLabel = string.Empty;
    [ObservableProperty] private string _enterHint = string.Empty;
    [ObservableProperty] private string _editModeKeyHint = string.Empty;
    [ObservableProperty] private string _barcodeInputModeDisplay = string.Empty;
    [ObservableProperty] private BarcodeInputMode _barcodeInputMode = BarcodeInputMode.Scanner;
    [ObservableProperty] private bool _isCompactMode;
    [ObservableProperty] private string _compactStatusText = string.Empty;
    [ObservableProperty] private bool _isCompactStatusError;
    [ObservableProperty] private bool _isCompactStatusSuccess;
    [ObservableProperty] private string _compactModeLabel = string.Empty;
    [ObservableProperty] private string _exitCompactModeLabel = string.Empty;
    [ObservableProperty] private string _compactReadyLabel = string.Empty;
    [ObservableProperty] private string _compactEditBadgeText = string.Empty;
    [ObservableProperty] private bool _isGlobalKeyLockActive;
    [ObservableProperty] private string _globalKeyLockBadgeText = "🔓 E/B";
    [ObservableProperty] private bool _isAltHeld;

    public event EventHandler<bool>? CompactModeChanged;

    public bool IsScannerMode => BarcodeInputMode == BarcodeInputMode.Scanner;
    public bool IsKeyboardMode => BarcodeInputMode == BarcodeInputMode.Keyboard;

    public string ChromeTitle => PageTitle;
    public string ChromeDescription => ScanPrompt;
    public bool ShowChromeBack => false;
    public string ChromeBackLabel => string.Empty;
    public ICommand? ChromeBackCommand => null;
    public bool ShowChromePrimary => false;
    public string ChromePrimaryLabel => string.Empty;
    public ICommand? ChromePrimaryCommand => null;
    public bool ChromePrimaryEnabled => true;
    public string ChromePrimaryHint => string.Empty;
    public bool ShowChromeSecondary => false;
    public string ChromeSecondaryLabel => string.Empty;
    public ICommand? ChromeSecondaryCommand => null;
    public bool ShowChromeTertiary => false;
    public string ChromeTertiaryLabel => string.Empty;
    public ICommand? ChromeTertiaryCommand => null;
    public string ChromeStatusMessage => StatusMessage;
    public bool ChromeIsStatusError => IsStatusError;

    public void RefreshLabels()
    {
        PageTitle = _localization.Get("Print.Title");
        ApplyInputMode();
        EditModeLabel = _localization.Get("Print.EditMode");
        EditModeOnLabel = _localization.Get("Print.EditModeOn");
        EditModeOffLabel = _localization.Get("Print.EditModeOff");
        EditModeActiveBadge = _localization.Get("Print.EditModeActiveBadge");
        EditModeInactiveBadge = _localization.Get("Print.EditModeInactiveBadge");
        EditModeActiveHint = _localization.Get("Print.EditModeActiveHint");
        EditModeKeyHint = _localization.Get("Print.EditModeKeyHint");
        QuantityLabel = _localization.Get("Print.Quantity");
        QuantityShortLabel = _localization.Get("Print.QuantityShort");
        SaveQuantityAsDefaultLabel = _localization.Get("Print.SaveQuantityAsDefault");
        PrintLabel = _localization.Get("Print.Print");
        CancelLabel = _localization.Get("Print.Cancel");
        SaveToProductLabel = _localization.Get("Dialog.SaveToProduct");
        TestPrintLabel = _localization.Get("Print.TestPrint");
        OpenSettingsLabel = _localization.Get("Print.OpenSettings");
        EnterHint = _localization.Get("Print.EnterHint");

        CompactModeLabel = _localization.Get("Print.CompactMode");
        ExitCompactModeLabel = _localization.Get("Print.ExitCompactMode");
        CompactReadyLabel = _localization.Get("Print.CompactReady");
        CompactEditBadgeText = IsEditMode ? _localization.Get("Print.CompactEditOnBadge") : _localization.Get("Print.CompactEditOffBadge");

        if (string.IsNullOrWhiteSpace(CompactStatusText) || (!IsCompactStatusError && !IsCompactStatusSuccess))
            CompactStatusText = CompactReadyLabel;

        RecentJobsTitle = _localization.Get("Print.RecentJobs");
        NoRecentJobsText = _localization.Get("Print.NoRecentJobs");
        ReprintLabel = _localization.Get("Print.Reprint");
        EditAndReprintLabel = _localization.Get("Print.EditAndReprint");
        StatusPrintingLabel = _localization.Get("Print.StatusPrinting");
        StatusSuccessLabel = _localization.Get("Print.StatusSuccess");
        StatusFailedLabel = _localization.Get("Print.StatusFailed");
        StatusQueuedLabel = _localization.Get("Print.StatusQueued");
        ViewAllHistoryLabel = _localization.Get("Print.ViewAllHistory");

        RefreshPrinterStatus();

        if (!IsEditMode && !IsEditDialogOpen)
            SetStatus(_localization.Get("Status.ReadyToScan"));
        UpdateEditDialogTitle();
    }

    public void RefreshPrinterStatus()
    {
        var settings = _settings.Load();
        PrinterName = settings.PrinterName ?? string.Empty;
        HasConfiguredPrinter = !string.IsNullOrWhiteSpace(PrinterName);

        if (!HasConfiguredPrinter)
        {
            IsPrinterReady = false;
            PrinterStatusText = _localization.Get("Print.NoPrinterConfigured");
            return;
        }

        var status = _printer.GetPrinterStatus(PrinterName);
        IsPrinterReady = status.IsReady;

        var engine = _printer.DetectEngine(PrinterName);
        var engineBadge = engine == PrinterEngineType.ZplRaw ? "ZPL" : "GDI/PDF";
        var sizeInfo = $"{settings.LabelSize.WidthMm:0.##}×{settings.LabelSize.HeightMm:0.##} mm";

        if (!status.Exists)
        {
            PrinterStatusText = _localization.Get("Print.PrinterNotFoundFormat", PrinterName);
        }
        else if (!status.IsOnline)
        {
            PrinterStatusText = _localization.Get("Print.PrinterOfflineFormat", PrinterName);
        }
        else if (status.IsInError)
        {
            PrinterStatusText = _localization.Get("Print.PrinterErrorFormat", PrinterName);
        }
        else
        {
            PrinterStatusText = _localization.Get("Print.PrinterReadyFormat", PrinterName, engineBadge, sizeInfo);
        }
    }

    public void ApplyInputMode()
    {
        var settings = _settings.Load();
        BarcodeInputMode = settings.BarcodeInputMode;
        ScanPrompt = BarcodeInputMode == BarcodeInputMode.Keyboard
            ? _localization.Get("Print.KeyboardPrompt")
            : _localization.Get("Print.ScanPrompt");
        ScanPlaceholder = BarcodeInputMode == BarcodeInputMode.Keyboard
            ? _localization.Get("Print.ScanPlaceholderKeyboard")
            : _localization.Get("Print.ScanPlaceholderScanner");
        BarcodeInputModeDisplay = BarcodeInputMode == BarcodeInputMode.Keyboard
            ? _localization.Get("Print.InputModeKeyboard")
            : _localization.Get("Print.InputModeScanner");
        RefreshPrinterStatus();
        OnPropertyChanged(nameof(IsScannerMode));
        OnPropertyChanged(nameof(IsKeyboardMode));
    }

    [RelayCommand]
    private void NavigateToHistory() => _navigation.Navigate("History");

    public void FocusScan()
    {
        if (BarcodeInputMode == BarcodeInputMode.Keyboard && !string.IsNullOrWhiteSpace(ScanText))
            return;

        RequestScanFocus = ++_focusToken;
        if (!IsEditDialogOpen && string.IsNullOrWhiteSpace(StatusMessage))
            SetStatus(_localization.Get("Status.ReadyToScan"));
    }

    partial void OnIsEditModeChanged(bool value)
    {
        CompactEditBadgeText = value
            ? _localization.Get("Print.CompactEditOnBadge")
            : _localization.Get("Print.CompactEditOffBadge");

        SetStatus(value
            ? _localization.Get("Print.EditMode")
            : _localization.Get("Status.ReadyToScan"));
        FocusScan();
    }

    partial void OnIsCompactModeChanged(bool value)
    {
        if (value)
        {
            _keyboardHook.Start();
        }
        else
        {
            _keyboardHook.Stop();
        }

        CompactModeChanged?.Invoke(this, value);
        FocusScan();
    }

    partial void OnIsGlobalKeyLockActiveChanged(bool value)
    {
        _keyboardHook.IsKeyLockActive = value;
        GlobalKeyLockBadgeText = value ? "🔒 E/B" : "🔓 E/B";
    }

    [RelayCommand]
    private void ToggleGlobalKeyLock()
    {
        IsGlobalKeyLockActive = !IsGlobalKeyLockActive;
    }

    private void OnGlobalBarcodeScanned(string barcode)
    {
        if (string.IsNullOrWhiteSpace(barcode)) return;

        System.Windows.Application.Current?.Dispatcher?.BeginInvoke(async () =>
        {
            if (IsEditMode)
            {
                await OpenEditAsync(barcode.Trim());
            }
            else
            {
                await ExecutePrintPipelineAsync(barcode.Trim(), Quantity, null, false);
            }
        });
    }

    private void OnGlobalToggleCompactRequested()
    {
        System.Windows.Application.Current?.Dispatcher?.BeginInvoke(() =>
        {
            ToggleCompactMode();
        });
    }

    private void OnGlobalToggleEditRequested()
    {
        System.Windows.Application.Current?.Dispatcher?.BeginInvoke(() =>
        {
            ToggleEditMode();
        });
    }

    private void OnGlobalAltStateChanged(bool isHeld)
    {
        System.Windows.Application.Current?.Dispatcher?.BeginInvoke(() =>
        {
            IsAltHeld = isHeld;
        });
    }

    partial void OnCurrentProductNameChanged(string value) => UpdateEditDialogTitle();

    private void UpdateEditDialogTitle()
    {
        EditDialogTitle = string.IsNullOrWhiteSpace(CurrentProductName)
            ? _localization.Get("Print.EditMode")
            : _localization.Get("Print.EditDialogTitle", CurrentProductName);
    }

    private void SetStatus(string message, bool isError = false)
    {
        IsStatusError = isError;
        StatusMessage = message;
    }

    [RelayCommand]
    private async Task SubmitScanAsync()
    {
        var raw = ScanText;
        ScanText = string.Empty;

        if (string.IsNullOrWhiteSpace(raw))
            return;

        try
        {
            if (IsEditMode)
            {
                await OpenEditAsync(raw.Trim());
            }
            else
            {
                await ExecutePrintPipelineAsync(raw.Trim(), Quantity, null, false);
            }
        }
        catch (Exception ex)
        {
            _log.Error("Scan submit failed.", ex);
            SetStatus(_localization.Get("Error.Generic"), isError: true);
            CompactStatusText = _localization.Get("Print.CompactErrorFormat", _localization.Get("Error.Generic"));
            IsCompactStatusError = true;
            IsCompactStatusSuccess = false;
        }
        finally
        {
            if (!IsEditDialogOpen)
                FocusScan();
        }
    }

    [RelayCommand]
    private void ToggleEditMode()
    {
        IsEditMode = !IsEditMode;
    }

    [RelayCommand]
    private void ToggleCompactMode()
    {
        IsCompactMode = !IsCompactMode;
    }

    private async Task ExecutePrintPipelineAsync(
        string barcode,
        int quantity,
        IReadOnlyDictionary<string, string>? overrides,
        bool saveOverrides)
    {
        CompactStatusText = _localization.Get("Print.CompactPrinting");
        IsCompactStatusError = false;
        IsCompactStatusSuccess = false;

        var jobItem = new RecentPrintItem
        {
            Barcode = barcode,
            ProductName = barcode,
            Quantity = quantity,
            Timestamp = DateTimeOffset.UtcNow,
            Status = PrintStatus.Printing,
            FieldValues = overrides is not null ? new Dictionary<string, string>(overrides, StringComparer.OrdinalIgnoreCase) : []
        };

        var existingProduct = await _products.GetByBarcodeAsync(barcode);
        if (existingProduct is not null)
            jobItem.ProductName = existingProduct.Name;

        RecentJobs.Insert(0, jobItem);
        while (RecentJobs.Count > 10)
            RecentJobs.RemoveAt(RecentJobs.Count - 1);
        OnPropertyChanged(nameof(HasRecentJobs));

        var result = await _pipeline.PrintByBarcodeAsync(barcode, quantity, overrides, saveOverrides);
        if (result.IsSuccess)
        {
            jobItem.Status = PrintStatus.Success;
            jobItem.ProductName = result.Value?.ProductName ?? jobItem.ProductName;
            jobItem.TypeId = result.Value?.TypeId ?? jobItem.TypeId;
            SetStatus(_localization.Get("Success.Printed"));
            CompactStatusText = _localization.Get("Print.CompactSuccessFormat", jobItem.ProductName, quantity);
            IsCompactStatusSuccess = true;
            IsCompactStatusError = false;
            Quantity = 1;
        }
        else
        {
            jobItem.Status = PrintStatus.Failed;
            jobItem.ErrorMessage = _localization.LocalizeMessage(result.Error);
            SetStatus(jobItem.ErrorMessage, isError: true);
            CompactStatusText = _localization.Get("Print.CompactErrorFormat", jobItem.ErrorMessage);
            IsCompactStatusError = true;
            IsCompactStatusSuccess = false;
        }
        OnPropertyChanged(nameof(HasRecentJobs));
    }

    [RelayCommand]
    private async Task ReprintJobAsync(RecentPrintItem? item)
    {
        if (item is null || string.IsNullOrWhiteSpace(item.Barcode))
            return;

        await ExecutePrintPipelineAsync(item.Barcode, item.Quantity, item.FieldValues, false);
    }

    [RelayCommand]
    private async Task EditAndReprintJobAsync(RecentPrintItem? item)
    {
        if (item is null || string.IsNullOrWhiteSpace(item.Barcode))
            return;

        await OpenEditAsync(item.Barcode, item.FieldValues, item.Quantity);
    }

    private async Task OpenEditAsync(
        string barcode,
        IReadOnlyDictionary<string, string>? initialOverrides = null,
        int? initialQuantity = null)
    {
        var product = await _products.GetByBarcodeAsync(barcode);
        if (product is null)
        {
            var notFoundMsg = _localization.Get("Error.ProductNotFound");
            SetStatus(notFoundMsg, isError: true);
            CompactStatusText = _localization.Get("Print.CompactErrorFormat", notFoundMsg);
            IsCompactStatusError = true;
            IsCompactStatusSuccess = false;
            return;
        }

        var type = await _types.GetByIdAsync(product.TypeId);
        if (type is null)
        {
            SetStatus(_localization.Get("Error.TypeNotFound"), isError: true);
            return;
        }

        CurrentProductName = product.Name;
        Quantity = Math.Clamp(initialQuantity ?? (Quantity > 1 ? Quantity : _settings.Load().DefaultCopies), 1, 9999);
        SaveQuantityAsDefault = false;
        SaveToProduct = false;
        EditFields.Clear();

        // Edit-before-print: only print variables (weight, expiry, batch, ...) - not barcode/name.
        foreach (var field in type.Fields
                     .Where(f => f.Role == LabelFieldRole.PrintVariable)
                     .Where(f => !string.Equals(f.Key, "barcode", StringComparison.OrdinalIgnoreCase)
                                 && !string.Equals(f.Key, "name", StringComparison.OrdinalIgnoreCase))
                     .OrderBy(f => f.Key))
        {
            string? value = null;
            if (initialOverrides != null && initialOverrides.TryGetValue(field.Key, out var overrideVal))
                value = overrideVal;
            else
                product.Fields.TryGetValue(field.Key, out value);

            var label = _localization.GetFieldLabel(field.Key, field.DisplayName);
            EditFields.Add(new FieldValueItem(field.Key, label, value ?? field.DefaultValue ?? string.Empty));
        }

        _pendingBarcode = product.Barcode;
        IsEditDialogOpen = true;
    }

    [RelayCommand]
    private async Task ConfirmEditPrintAsync()
    {
        if (SaveQuantityAsDefault)
        {
            var settings = _settings.Load();
            settings.DefaultCopies = Math.Clamp(Quantity, 1, 9999);
            _settings.Save(settings);
        }

        var overrides = EditFields.ToDictionary(f => f.Key, f => f.Value, StringComparer.OrdinalIgnoreCase);
        var barcode = _pendingBarcode;
        var qty = Quantity;
        var saveToProd = SaveToProduct;

        IsEditDialogOpen = false;
        SaveToProduct = false;
        SaveQuantityAsDefault = false;

        await ExecutePrintPipelineAsync(barcode, qty, overrides, saveToProd);
        FocusScan();
    }

    public void ResetView()
    {
        IsEditDialogOpen = false;
        IsEditMode = false;
        ScanText = string.Empty;
        SetStatus(string.Empty);
    }

    [RelayCommand]
    private void IncrementQuantity() => Quantity = Math.Clamp(Quantity + 1, 1, 9999);

    [RelayCommand]
    private void DecrementQuantity() => Quantity = Math.Clamp(Quantity - 1, 1, 9999);

    [RelayCommand]
    private void SetQuantityPreset(object? param)
    {
        if (param is int count)
            Quantity = Math.Clamp(count, 1, 9999);
        else if (param is string str && int.TryParse(str, out var parsed))
            Quantity = Math.Clamp(parsed, 1, 9999);
    }

    [RelayCommand]
    private void OpenSettings() => _navigation.Navigate("Settings");

    [RelayCommand]
    private async Task TestPrintAsync()
    {
        try
        {
            RefreshPrinterStatus();
            var settings = _settings.Load();
            if (string.IsNullOrWhiteSpace(settings.PrinterName) || !HasConfiguredPrinter)
            {
                SetStatus(_localization.Get("Print.TestPrintNoPrinter"), isError: true);
                return;
            }

            var status = _printer.GetPrinterStatus(settings.PrinterName);
            if (!status.Exists)
            {
                SetStatus(_localization.Get("Print.TestPrintPrinterNotFound", settings.PrinterName), isError: true);
                return;
            }
            if (!status.IsOnline)
            {
                SetStatus(_localization.LocalizeMessage(ErrorKeys.PrinterOffline), isError: true);
                return;
            }
            if (status.IsInError)
            {
                SetStatus(_localization.LocalizeMessage(ErrorKeys.PrinterError), isError: true);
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
                print = await _printer.PrintRawAsync(settings.PrinterName, zpl);
            }
            else
            {
                print = await _printer.PrintDocumentAsync(settings.PrinterName, layout, settings.LabelSize, values, 1, fieldLabels);
            }

            if (print.Success)
            {
                SetStatus(_localization.Get("Print.TestPrintSuccess", settings.PrinterName));
            }
            else
            {
                SetStatus(_localization.LocalizeMessage(print.ErrorMessage), isError: true);
            }
        }
        catch (Exception ex)
        {
            _log.Error("Test print failed.", ex);
            SetStatus(_localization.Get("Error.Generic"), isError: true);
        }
    }

    [RelayCommand]
    private void CancelEditPrint()
    {
        IsEditDialogOpen = false;
        SaveQuantityAsDefault = false;
        FocusScan();
    }
}
