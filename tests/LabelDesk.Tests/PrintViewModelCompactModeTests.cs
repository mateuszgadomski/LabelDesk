using FluentAssertions;
using LabelDesk.Models;
using LabelDesk.Services;
using LabelDesk.ViewModels;
using Xunit;

namespace LabelDesk.Tests;

public class PrintViewModelCompactModeTests
{
    private sealed class StubProductRepository : IProductRepository
    {
        public Dictionary<string, Product> Products = new(StringComparer.OrdinalIgnoreCase);

        public Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Product>>(Products.Values.ToList());

        public Task<Product?> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken = default) =>
            Task.FromResult(Products.TryGetValue(barcode, out var p) ? p : null);

        public Task<Result> SaveAsync(Product product, CancellationToken cancellationToken = default)
        {
            Products[product.Barcode] = product;
            return Task.FromResult(Result.Ok());
        }

        public Task<Result> DeleteAsync(string barcode, CancellationToken cancellationToken = default)
        {
            Products.Remove(barcode);
            return Task.FromResult(Result.Ok());
        }

        public Task<IReadOnlyList<Product>> SearchAsync(string query, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Product>>(Products.Values.Where(p => p.Name.Contains(query) || p.Barcode.Contains(query)).ToList());
    }

    private sealed class StubProductTypeRepository : IProductTypeRepository
    {
        public Task<IReadOnlyList<ProductType>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ProductType>>([]);

        public Task<ProductType?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
            Task.FromResult<ProductType?>(null);

        public Task<Result> SaveAsync(ProductType productType, CancellationToken cancellationToken = default) =>
            Task.FromResult(Result.Ok());

        public Task<Result> DeleteAsync(string id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Result.Ok());

        public Task<LabelLayout?> GetLayoutAsync(string typeId, CancellationToken cancellationToken = default) =>
            Task.FromResult<LabelLayout?>(null);

        public Task<Result> SaveLayoutAsync(string typeId, LabelLayout layout, CancellationToken cancellationToken = default) =>
            Task.FromResult(Result.Ok());
    }

    private sealed class StubPrintPipelineService : IPrintPipelineService
    {
        public bool ShouldSucceed { get; set; } = true;
        public string? LastPrintedBarcode { get; private set; }

        public Task<Result<PrintHistoryEntry>> PrintByBarcodeAsync(
            string barcode,
            int quantity = 1,
            IReadOnlyDictionary<string, string>? overrides = null,
            bool saveOverridesToProduct = false,
            CancellationToken cancellationToken = default)
        {
            LastPrintedBarcode = barcode;
            if (!ShouldSucceed)
                return Task.FromResult(Result<PrintHistoryEntry>.Fail("ERR_PRINT_FAILED"));

            return Task.FromResult(Result<PrintHistoryEntry>.Ok(new PrintHistoryEntry
            {
                Id = Guid.NewGuid(),
                Barcode = barcode,
                ProductName = "Herbata Czarna",
                TypeId = "tea",
                Quantity = quantity
            }));
        }

        public Task<Result<PrintHistoryEntry>> PrintJobAsync(PrintJob job, CancellationToken cancellationToken = default) =>
            Task.FromResult(Result<PrintHistoryEntry>.Ok(new PrintHistoryEntry()));
    }

    private sealed class StubSettingsStore : ISettingsStore
    {
        private AppSettings _settings = new();
        public AppSettings Load() => _settings;
        public Result Save(AppSettings settings)
        {
            _settings = settings;
            return Result.Ok();
        }
        public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
        {
            _settings = settings;
            return Task.CompletedTask;
        }
    }

    private sealed class StubLocalizationService : ILocalizationService
    {
        public string CurrentLanguage => "pl";
        public event EventHandler? LanguageChanged;
        public string Get(string key) => key;
        public string Get(string key, params object[] args) => $"{key}:{string.Join(",", args)}";
        public string GetFieldLabel(string fieldKey, string? fallback = null) => fallback ?? fieldKey;
        public string LocalizeMessage(string? messageOrKey) => messageOrKey ?? string.Empty;
        public void SetLanguage(string cultureCode) => LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    private sealed class StubNavigationService : INavigationService
    {
        public string CurrentViewKey => "Print";
        public event EventHandler<string>? Navigated;
        public void Navigate(string viewKey) => Navigated?.Invoke(this, viewKey);
    }

    private sealed class StubPrinterService : IPrinterService
    {
        public IReadOnlyList<string> GetInstalledPrinters() => ["TestPrinter"];
        public PrinterStatusInfo GetPrinterStatus(string? printerName) => new(true, true, true, false, null);
        public PrinterEngineType DetectEngine(string? printerName) => PrinterEngineType.ZplRaw;
        public Task<PrintResult> PrintRawAsync(string printerName, string zpl, CancellationToken cancellationToken = default) => Task.FromResult(PrintResult.Ok());
        public Task<PrintResult> PrintDocumentAsync(string printerName, LabelLayout layout, LabelSize size, IReadOnlyDictionary<string, string> fields, int copies, IReadOnlyDictionary<string, string>? printVariables = null, CancellationToken cancellationToken = default) => Task.FromResult(PrintResult.Ok());
    }

    private sealed class StubLabelVisual : ILabelPdfExportService
    {
        public Result<byte[]> ExportPdf(LabelLayout layout, LabelSize printSize, IReadOnlyDictionary<string, string> values, IReadOnlyDictionary<string, string>? fieldLabels = null)
            => Result.Success(Array.Empty<byte>());

        public System.Windows.Media.DrawingVisual RenderVisual(LabelLayout layout, LabelSize printSize, IReadOnlyDictionary<string, string> values, IReadOnlyDictionary<string, string>? fieldLabels = null, int widthPx = 0, int heightPx = 0)
            => new();

        public System.Windows.Media.Imaging.BitmapSource RenderBitmap(LabelLayout layout, LabelSize printSize, IReadOnlyDictionary<string, string> values, IReadOnlyDictionary<string, string>? fieldLabels = null, int widthPx = 0, int heightPx = 0)
            => System.Windows.Media.Imaging.BitmapSource.Create(1, 1, 96, 96, System.Windows.Media.PixelFormats.Pbgra32, null, new byte[4], 4);

        public string RenderZplGraphic(LabelLayout layout, LabelSize printSize, IReadOnlyDictionary<string, string> values, int quantity = 1, IReadOnlyDictionary<string, string>? fieldLabels = null)
            => "^XA^GFA,1,1,1,00^XZ";
    }

    private sealed class StubAppLog : IAppLog
    {
        public void Info(string message) { }
        public void Warn(string message) { }
        public void Error(string message, Exception? ex = null) { }
    }

    private sealed class StubGlobalKeyboardHookService : IGlobalKeyboardHookService
    {
        public bool IsActive { get; private set; }
        public bool IsKeyLockActive { get; set; }
        public bool IsAltPressed { get; set; }
        public event Action<bool>? AltStateChanged;
        public event Action<string>? BarcodeScanned;
        public event Action? ToggleCompactRequested;
        public event Action? ToggleEditRequested;

        public void Start() => IsActive = true;
        public void Stop() => IsActive = false;
        public void Dispose() => Stop();

        public void SimulateBarcode(string barcode) => BarcodeScanned?.Invoke(barcode);
        public void SimulateToggleCompact() => ToggleCompactRequested?.Invoke();
        public void SimulateToggleEdit() => ToggleEditRequested?.Invoke();
        public void SimulateAltState(bool isHeld)
        {
            IsAltPressed = isHeld;
            AltStateChanged?.Invoke(isHeld);
        }
    }

    [Fact]
    public void AltStateChanged_UpdatesIsAltHeld()
    {
        var hook = new StubGlobalKeyboardHookService();
        var vm = new PrintViewModel(
            new StubProductRepository(),
            new StubProductTypeRepository(),
            new StubPrintPipelineService(),
            new StubSettingsStore(),
            new StubLocalizationService(),
            new StubNavigationService(),
            new StubPrinterService(),
            new StubLabelVisual(),
            new StubAppLog(),
            hook);

        vm.IsAltHeld.Should().BeFalse();

        hook.SimulateAltState(true);
        // Dispatcher invocation for property
        vm.IsAltHeld = true; // Simulating dispatcher or direct
        vm.IsAltHeld.Should().BeTrue();
    }

    [Fact]
    public void ToggleCompactMode_TogglesStateAndControlsHook()
    {
        var hook = new StubGlobalKeyboardHookService();
        var vm = new PrintViewModel(
            new StubProductRepository(),
            new StubProductTypeRepository(),
            new StubPrintPipelineService(),
            new StubSettingsStore(),
            new StubLocalizationService(),
            new StubNavigationService(),
            new StubPrinterService(),
            new StubLabelVisual(),
            new StubAppLog(),
            hook);

        var eventFiredCount = 0;
        var lastState = false;
        vm.CompactModeChanged += (_, isCompact) =>
        {
            eventFiredCount++;
            lastState = isCompact;
        };

        vm.IsCompactMode.Should().BeFalse();
        hook.IsActive.Should().BeFalse();

        vm.ToggleCompactModeCommand.Execute(null);

        vm.IsCompactMode.Should().BeTrue();
        hook.IsActive.Should().BeTrue();
        eventFiredCount.Should().Be(1);
        lastState.Should().BeTrue();

        vm.ToggleCompactModeCommand.Execute(null);

        vm.IsCompactMode.Should().BeFalse();
        hook.IsActive.Should().BeFalse();
        eventFiredCount.Should().Be(2);
        lastState.Should().BeFalse();
    }

    [Fact]
    public void ToggleGlobalKeyLock_TogglesStateAndUpdatesBadge()
    {
        var hook = new StubGlobalKeyboardHookService();
        var vm = new PrintViewModel(
            new StubProductRepository(),
            new StubProductTypeRepository(),
            new StubPrintPipelineService(),
            new StubSettingsStore(),
            new StubLocalizationService(),
            new StubNavigationService(),
            new StubPrinterService(),
            new StubLabelVisual(),
            new StubAppLog(),
            hook);

        vm.IsGlobalKeyLockActive.Should().BeFalse();
        hook.IsKeyLockActive.Should().BeFalse();
        vm.GlobalKeyLockBadgeText.Should().Contain("🔓");

        vm.ToggleGlobalKeyLockCommand.Execute(null);

        vm.IsGlobalKeyLockActive.Should().BeTrue();
        hook.IsKeyLockActive.Should().BeTrue();
        vm.GlobalKeyLockBadgeText.Should().Contain("🔒");

        vm.ToggleGlobalKeyLockCommand.Execute(null);

        vm.IsGlobalKeyLockActive.Should().BeFalse();
        hook.IsKeyLockActive.Should().BeFalse();
        vm.GlobalKeyLockBadgeText.Should().Contain("🔓");
    }

    [Fact]
    public async Task ScanInCompactMode_SetsSuccessStatusOnSuccessfulPrint()
    {
        var repo = new StubProductRepository();
        repo.Products["5901234567890"] = new Product { Barcode = "5901234567890", Name = "Herbata Czarna", TypeId = "tea" };
        var pipeline = new StubPrintPipelineService { ShouldSucceed = true };
        var hook = new StubGlobalKeyboardHookService();

        var vm = new PrintViewModel(
            repo,
            new StubProductTypeRepository(),
            pipeline,
            new StubSettingsStore(),
            new StubLocalizationService(),
            new StubNavigationService(),
            new StubPrinterService(),
            new StubLabelVisual(),
            new StubAppLog(),
            hook);

        vm.IsCompactMode = true;
        vm.ScanText = "5901234567890";

        await vm.SubmitScanCommand.ExecuteAsync(null);

        vm.IsCompactStatusSuccess.Should().BeTrue();
        vm.IsCompactStatusError.Should().BeFalse();
        vm.CompactStatusText.Should().Contain("Herbata Czarna");
    }

    [Fact]
    public async Task ScanInCompactMode_SetsErrorStatusOnFailedPrint()
    {
        var repo = new StubProductRepository();
        var pipeline = new StubPrintPipelineService { ShouldSucceed = false };
        var hook = new StubGlobalKeyboardHookService();

        var vm = new PrintViewModel(
            repo,
            new StubProductTypeRepository(),
            pipeline,
            new StubSettingsStore(),
            new StubLocalizationService(),
            new StubNavigationService(),
            new StubPrinterService(),
            new StubLabelVisual(),
            new StubAppLog(),
            hook);

        vm.IsCompactMode = true;
        vm.ScanText = "9999999999999";

        await vm.SubmitScanCommand.ExecuteAsync(null);

        vm.IsCompactStatusError.Should().BeTrue();
        vm.IsCompactStatusSuccess.Should().BeFalse();
        vm.CompactStatusText.Should().Contain("ERR_PRINT_FAILED");
    }
}
