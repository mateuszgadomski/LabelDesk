using LabelDesk.Models;

namespace LabelDesk.Services;

public interface IDataPathService
{
    string RootDataFolder { get; }
    string ProductsFolder { get; }
    string ProductTypesFolder { get; }
    string HistoryFolder { get; }
    string SettingsFilePath { get; }
    string LogsFolder { get; }
    string GetProductTypeFolder(string typeId);
    string GetProductFilePath(string barcode);
    void EnsureFolders();
}

public interface IDataBootstrapper
{
    Result EnsureSeeded();
}

public interface ISettingsStore
{
    AppSettings Load();
    Result Save(AppSettings settings);
}

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Product?> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken = default);
    Task<Result> SaveAsync(Product product, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(string barcode, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Product>> SearchAsync(string query, CancellationToken cancellationToken = default);
}

public interface IProductTypeRepository
{
    Task<IReadOnlyList<ProductType>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ProductType?> GetByIdAsync(string typeId, CancellationToken cancellationToken = default);
    Task<Result> SaveAsync(ProductType type, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(string typeId, CancellationToken cancellationToken = default);
    Task<LabelLayout?> GetLayoutAsync(string typeId, CancellationToken cancellationToken = default);
    Task<Result> SaveLayoutAsync(string typeId, LabelLayout layout, CancellationToken cancellationToken = default);
}

public interface IPrintHistoryRepository
{
    Task AddAsync(PrintHistoryEntry entry, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PrintHistoryEntry>> GetRecentAsync(int maxDays = 30, CancellationToken cancellationToken = default);
    Task<int> CleanupAsync(int retentionDays, CancellationToken cancellationToken = default);
    Task<int> ClearAllAsync(CancellationToken cancellationToken = default);
}

public interface ILocalizationService
{
    event EventHandler? LanguageChanged;
    string CurrentLanguage { get; }
    void SetLanguage(string language);
    string Get(string key);
    string Get(string key, params object[] args);
    string GetFieldLabel(string fieldKey, string? fallback = null);
    /// <summary>Resolves Error.* keys and known English legacy messages to the current language.</summary>
    string LocalizeMessage(string? messageOrKey);
}

public interface IThemeService
{
    event EventHandler? ThemeChanged;
    bool IsDark { get; }
    void Apply(AppSettings settings);
    void RefreshFromLocalTime(AppSettings settings);
}

public interface IBarcodeService
{
    BarcodeSymbology Detect(string raw);
    Result<string> Normalize(string raw);
    bool IsValidEan13(string value);
    bool IsValidCode128(string value);
}

public interface ILabelRenderer
{
    string Render(
        LabelLayout layout,
        IReadOnlyDictionary<string, string> values,
        LabelSize printSize,
        int quantity = 1,
        IReadOnlyDictionary<string, string>? fieldLabels = null);
}

public interface IPrinterService
{
    IReadOnlyList<string> GetInstalledPrinters();
    PrinterStatusInfo GetPrinterStatus(string? printerName);
    PrinterEngineType DetectEngine(string? printerName);
    Task<PrintResult> PrintRawAsync(string printerName, string zpl, CancellationToken cancellationToken = default);
    Task<PrintResult> PrintDocumentAsync(
        string printerName,
        LabelLayout layout,
        LabelSize printSize,
        IReadOnlyDictionary<string, string> values,
        int quantity = 1,
        IReadOnlyDictionary<string, string>? fieldLabels = null,
        CancellationToken cancellationToken = default);
}

public interface IPrintService : IPrinterService;

public interface INavigationService
{
    event EventHandler<string>? Navigated;
    string CurrentViewKey { get; }
    void Navigate(string viewKey);
}

public interface IAppLog
{
    void Info(string message);
    void Warn(string message);
    void Error(string message, Exception? exception = null);
}

public interface IPrintPipelineService
{
    Task<Result<PrintHistoryEntry>> PrintByBarcodeAsync(string barcode, int quantity, IReadOnlyDictionary<string, string>? overrides = null, bool saveOverridesToProduct = false, CancellationToken cancellationToken = default);
    Task<Result<PrintHistoryEntry>> PrintJobAsync(PrintJob job, CancellationToken cancellationToken = default);
}
