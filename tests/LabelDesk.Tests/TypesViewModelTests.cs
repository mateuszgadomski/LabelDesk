using FluentAssertions;
using LabelDesk.Models;
using LabelDesk.Services;
using LabelDesk.ViewModels;

namespace LabelDesk.Tests;

public class TypesViewModelTests
{
    private class FakeLocalization : ILocalizationService
    {
        public string CurrentLanguage { get; set; } = "pl";
        public event EventHandler? LanguageChanged { add { } remove { } }
        public void SetLanguage(string language) => CurrentLanguage = language;
        public string Get(string key) => key;
        public string Get(string key, params object[] args) => args.Length > 0 ? string.Format(key, args) : key;
        public string GetFieldLabel(string key, string? fallbackDisplayName = null) => fallbackDisplayName ?? key;
        public string LocalizeMessage(string? messageOrKey) => messageOrKey ?? string.Empty;
    }

    private class FakeLog : IAppLog
    {
        public void Info(string message) { }
        public void Warn(string message) { }
        public void Error(string message, Exception? ex = null) { }
    }

    private class FakeProductRepo : IProductRepository
    {
        public List<Product> Products { get; } = [];
        public Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Product>>(Products.ToList());
        public Task<Product?> GetByBarcodeAsync(string barcode, CancellationToken ct = default) => Task.FromResult(Products.FirstOrDefault(p => p.Barcode == barcode));
        public Task<IReadOnlyList<Product>> SearchAsync(string query, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Product>>(Products.Where(p => p.Name.Contains(query) || p.Barcode.Contains(query)).ToList());
        public Task<Result> SaveAsync(Product product, CancellationToken ct = default) { Products.RemoveAll(p => p.Barcode == product.Barcode); Products.Add(product); return Task.FromResult(Result.Success()); }
        public Task<Result> DeleteAsync(string barcode, CancellationToken ct = default) { Products.RemoveAll(p => p.Barcode == barcode); return Task.FromResult(Result.Success()); }
    }

    private class FakeTypeRepo : IProductTypeRepository
    {
        public List<ProductType> Types { get; } = [];
        public Task<IReadOnlyList<ProductType>> GetAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ProductType>>(Types.ToList());
        public Task<ProductType?> GetByIdAsync(string id, CancellationToken ct = default) => Task.FromResult(Types.FirstOrDefault(t => t.Id == id));
        public Task<Result> SaveAsync(ProductType type, CancellationToken ct = default) { Types.RemoveAll(t => t.Id == type.Id); Types.Add(type); return Task.FromResult(Result.Success()); }
        public Task<Result> DeleteAsync(string id, CancellationToken ct = default) { Types.RemoveAll(t => t.Id == id); return Task.FromResult(Result.Success()); }
        public Task<LabelLayout?> GetLayoutAsync(string typeId, CancellationToken cancellationToken = default) => Task.FromResult<LabelLayout?>(new LabelLayout());
        public Task<Result> SaveLayoutAsync(string typeId, LabelLayout layout, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success());
    }

    private class FakeSettingsStore : ISettingsStore
    {
        public AppSettings Current { get; set; } = new();
        public AppSettings Load() => Current;
        public Result Save(AppSettings settings) { Current = settings; return Result.Success(); }
    }

    private class FakeConfirmation : IConfirmationDialogService
    {
        public bool Confirmed { get; set; } = true;
        public bool Confirm(string title, string message, string confirmButtonText = "", string cancelButtonText = "", bool isDanger = false, string dangerNotice = "") => Confirmed;
    }

    private class FakeTheme : IThemeService
    {
        public bool IsDark => true;
        public event EventHandler? ThemeChanged { add { } remove { } }
        public void Apply(AppSettings settings) { }
        public void RefreshFromLocalTime(AppSettings settings) { }
    }

    private class FakeBarcode : IBarcodeService
    {
        public BarcodeSymbology Detect(string raw) => BarcodeSymbology.Code128;
        public Result<string> Normalize(string raw) => Result<string>.Success(raw);
        public bool IsValidEan13(string value) => true;
        public bool IsValidCode128(string value) => true;
    }

    private class FakePdf : ILabelPdfExportService
    {
        public Result<byte[]> ExportPdf(LabelLayout layout, LabelSize printSize, IReadOnlyDictionary<string, string> values, IReadOnlyDictionary<string, string>? fieldLabels = null)
            => Result<byte[]>.Success([]);

        public System.Windows.Media.DrawingVisual RenderVisual(LabelLayout layout, LabelSize printSize, IReadOnlyDictionary<string, string> values, IReadOnlyDictionary<string, string>? fieldLabels = null, int widthPx = 0, int heightPx = 0)
            => new();

        public System.Windows.Media.Imaging.BitmapSource RenderBitmap(LabelLayout layout, LabelSize printSize, IReadOnlyDictionary<string, string> values, IReadOnlyDictionary<string, string>? fieldLabels = null, int widthPx = 0, int heightPx = 0)
            => System.Windows.Media.Imaging.BitmapSource.Create(1, 1, 96, 96, System.Windows.Media.PixelFormats.Pbgra32, null, new byte[4], 4);

        public string RenderZplGraphic(LabelLayout layout, LabelSize printSize, IReadOnlyDictionary<string, string> values, int quantity = 1, IReadOnlyDictionary<string, string>? fieldLabels = null)
            => "^XA^GFA,1,1,1,00^XZ";
    }

    private class FakeFileDialog : IFileDialogService
    {
        public string? PickSavePdf(string suggestedFileName) => null;
        public string? OpenFileDialog(string filter, string? defaultExt = null) => null;
        public string? SaveFileDialog(string suggestedFileName, string filter, string? defaultExt = null) => null;
    }

    private class FakePrinterService : IPrinterService
    {
        public IReadOnlyList<string> GetInstalledPrinters() => [];
        public PrinterStatusInfo GetPrinterStatus(string? printerName) => new(true, true, true, false, null);
        public PrinterEngineType DetectEngine(string? printerName) => PrinterEngineType.ZplRaw;
        public Task<PrintResult> PrintRawAsync(string printerName, string zpl, CancellationToken cancellationToken = default)
            => Task.FromResult(PrintResult.Ok());
        public Task<PrintResult> PrintDocumentAsync(string printerName, LabelLayout layout, LabelSize printSize, IReadOnlyDictionary<string, string> values, int quantity = 1, IReadOnlyDictionary<string, string>? fieldLabels = null, CancellationToken cancellationToken = default)
            => Task.FromResult(PrintResult.Ok());
    }

    private class FakeHistoryRepo : IPrintHistoryRepository
    {
        public Task AddAsync(PrintHistoryEntry entry, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<PrintHistoryEntry>> GetRecentAsync(int maxDays = 30, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<PrintHistoryEntry>>([]);
        public Task<int> CleanupAsync(int retentionDays, CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<int> ClearAllAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
    }

    private class FakeNav : INavigationService
    {
        public event EventHandler<string>? Navigated { add { } remove { } }
        public string CurrentViewKey => "Types";
        public void Navigate(string viewKey) { }
    }

    private static (TypesViewModel vm, FakeTypeRepo typeRepo, FakeProductRepo productRepo) CreateVm()
    {
        var typeRepo = new FakeTypeRepo();
        var productRepo = new FakeProductRepo();
        var loc = new FakeLocalization();
        var log = new FakeLog();
        var settings = new FakeSettingsStore();
        var confirm = new FakeConfirmation();
        var theme = new FakeTheme();
        var barcode = new FakeBarcode();
        var pdf = new FakePdf();
        var fileDialog = new FakeFileDialog();
        var printer = new FakePrinterService();
        var history = new FakeHistoryRepo();
        var help = new HelpViewModel(loc, log);
        var nav = new FakeNav();

        var settingsVm = new SettingsViewModel(settings, printer, theme, loc, history, pdf, log, help, nav, confirm);
        var layoutEditor = new LayoutEditorViewModel(typeRepo, productRepo, settings, loc, theme, barcode, pdf, fileDialog, settingsVm, confirm);
        var vm = new TypesViewModel(typeRepo, productRepo, loc, log, layoutEditor, confirm);

        return (vm, typeRepo, productRepo);
    }

    [Fact]
    public async Task Deleting_template_with_zero_products_removes_template_from_repository()
    {
        var (vm, typeRepo, productRepo) = CreateVm();
        var type1 = new ProductType { Id = "type-empty", Name = "Pusty Szablon" };
        var type2 = new ProductType { Id = "type-other", Name = "Inny Szablon" };
        typeRepo.Types.AddRange([type1, type2]);

        await vm.RefreshAsync();

        vm.SelectedType = vm.Types.First(t => t.Id == "type-empty");
        await vm.DeleteCommand.ExecuteAsync(null);

        typeRepo.Types.Should().NotContain(t => t.Id == "type-empty");
        typeRepo.Types.Should().ContainSingle(t => t.Id == "type-other");
        vm.Types.Should().NotContain(t => t.Id == "type-empty");
    }

    [Fact]
    public async Task Deleting_template_with_associated_products_removes_both_template_and_products()
    {
        var (vm, typeRepo, productRepo) = CreateVm();
        var type1 = new ProductType { Id = "tea", Name = "Herbata" };
        typeRepo.Types.Add(type1);
        productRepo.Products.Add(new Product { Barcode = "590111", Name = "Matcha", TypeId = "tea" });
        productRepo.Products.Add(new Product { Barcode = "590222", Name = "Sencha", TypeId = "tea" });

        await vm.RefreshAsync();

        vm.SelectedType = vm.Types.First(t => t.Id == "tea");
        await vm.DeleteCommand.ExecuteAsync(null);

        typeRepo.Types.Should().BeEmpty();
        productRepo.Products.Should().BeEmpty();
    }
}

