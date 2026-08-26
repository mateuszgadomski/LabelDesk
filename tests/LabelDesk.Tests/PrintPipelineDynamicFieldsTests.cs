using FluentAssertions;
using LabelDesk.Models;
using LabelDesk.Printing;
using LabelDesk.Services;
using LabelDesk.ViewModels;

namespace LabelDesk.Tests;

public class PrintPipelineDynamicFieldsTests
{
    private class FakeLog : IAppLog
    {
        public void Info(string message) { }
        public void Warn(string message) { }
        public void Error(string message, Exception? ex = null) { }
    }

    private class FakeLocalization : ILocalizationService
    {
        public string CurrentLanguage { get; set; } = "pl";
        public event EventHandler? LanguageChanged { add { } remove { } }
        public void SetLanguage(string language) => CurrentLanguage = language;
        public string Get(string key) => key;
        public string Get(string key, params object[] args) => args.Length > 0 ? $"{key} ({string.Join(", ", args)})" : key;
        public string GetFieldLabel(string key, string? fallbackDisplayName = null) => fallbackDisplayName ?? key;
        public string LocalizeMessage(string? messageOrKey) => messageOrKey ?? string.Empty;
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
        public Task<LabelLayout?> GetLayoutAsync(string typeId, CancellationToken cancellationToken = default)
        {
            var layout = new LabelLayout
            {
                Rows =
                [
                    new LayoutRow
                    {
                        Columns = [new LayoutElement { FieldKey = "dynamic_msg" }]
                    }
                ]
            };
            return Task.FromResult<LabelLayout?>(layout);
        }
        public Task<Result> SaveLayoutAsync(string typeId, LabelLayout layout, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success());
    }

    private class FakeSettingsStore : ISettingsStore
    {
        public AppSettings Current { get; set; } = new() { PrinterName = "TestPrinter" };
        public AppSettings Load() => Current;
        public Result Save(AppSettings settings) { Current = settings; return Result.Success(); }
    }

    private class FakePrinterService : IPrinterService
    {
        public List<string> PrintedRaw { get; } = [];
        public PrinterStatusInfo GetPrinterStatus(string? printerName) =>
            new(IsConfigured: true, Exists: true, IsOnline: true, IsInError: false, ErrorKey: null);
        public IReadOnlyList<string> GetInstalledPrinters() => ["TestPrinter"];
        public PrinterEngineType DetectEngine(string? printerName) => PrinterEngineType.ZplRaw;
        public Task<PrintResult> PrintRawAsync(string printerName, string zplData, CancellationToken cancellationToken = default)
        {
            PrintedRaw.Add(zplData);
            return Task.FromResult(new PrintResult { Success = true });
        }
        public Task<PrintResult> PrintDocumentAsync(string printerName, LabelLayout layout, LabelSize size, IReadOnlyDictionary<string, string> values, int copies, IReadOnlyDictionary<string, string>? fieldLabels = null, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new PrintResult { Success = true });
        }
    }

    private class FakeHistoryRepo : IPrintHistoryRepository
    {
        public List<PrintHistoryEntry> Entries { get; } = [];
        public Task<IReadOnlyList<PrintHistoryEntry>> GetRecentAsync(int maxDays = 30, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<PrintHistoryEntry>>(Entries.ToList());
        public Task AddAsync(PrintHistoryEntry entry, CancellationToken ct = default) { Entries.Add(entry); return Task.CompletedTask; }
        public Task<int> CleanupAsync(int retentionDays, CancellationToken ct = default) => Task.FromResult(0);
        public Task<int> ClearAllAsync(CancellationToken ct = default) { Entries.Clear(); return Task.FromResult(0); }
    }

    private class FakeVisualRenderer : ILabelPdfExportService
    {
        public IReadOnlyDictionary<string, string>? LastRenderedValues { get; private set; }

        public Result<byte[]> ExportPdf(LabelLayout layout, LabelSize printSize, IReadOnlyDictionary<string, string> values, IReadOnlyDictionary<string, string>? fieldLabels = null)
            => Result.Success(Array.Empty<byte>());

        public System.Windows.Media.DrawingVisual RenderVisual(LabelLayout layout, LabelSize printSize, IReadOnlyDictionary<string, string> values, IReadOnlyDictionary<string, string>? fieldLabels = null, int widthPx = 0, int heightPx = 0)
            => new();

        public System.Windows.Media.Imaging.BitmapSource RenderBitmap(LabelLayout layout, LabelSize printSize, IReadOnlyDictionary<string, string> values, IReadOnlyDictionary<string, string>? fieldLabels = null, int widthPx = 0, int heightPx = 0)
            => System.Windows.Media.Imaging.BitmapSource.Create(1, 1, 96, 96, System.Windows.Media.PixelFormats.Pbgra32, null, new byte[4], 4);

        public string RenderZplGraphic(LabelLayout layout, LabelSize printSize, IReadOnlyDictionary<string, string> values, int quantity = 1, IReadOnlyDictionary<string, string>? fieldLabels = null)
        {
            LastRenderedValues = values;
            return "^XA^GFA,1,1,1,00^XZ";
        }
    }

    [Fact]
    public async Task PrintPipeline_evaluates_dynamic_fields_for_renderer()
    {
        var productRepo = new FakeProductRepo();
        var typeRepo = new FakeTypeRepo();
        var visual = new FakeVisualRenderer();
        var printer = new FakePrinterService();
        var settings = new FakeSettingsStore();
        var history = new FakeHistoryRepo();
        var barcode = new BarcodeService();
        var log = new FakeLog();
        var dynamicFields = new DynamicFieldService();

        var type = new ProductType
        {
            Id = "tea",
            Name = "Herbata",
            Fields =
            [
                new LabelField { Key = "barcode", Role = LabelFieldRole.Product },
                new LabelField { Key = "name", Role = LabelFieldRole.Product },
                new LabelField { Key = "dynamic_msg", Role = LabelFieldRole.Dynamic, DefaultValue = "random:Miłego dnia!|Świetnie dziś wyglądasz!" }
            ]
        };
        typeRepo.Types.Add(type);

        var product = new Product
        {
            Barcode = "5901234567890",
            Name = "Zielona Herbata",
            TypeId = "tea"
        };
        productRepo.Products.Add(product);

        var pipeline = new PrintPipelineService(productRepo, typeRepo, printer, settings, history, barcode, log, dynamicFields, visual);

        var result = await pipeline.PrintByBarcodeAsync("5901234567890", 1);

        result.IsSuccess.Should().BeTrue();
        visual.LastRenderedValues.Should().NotBeNull();
        visual.LastRenderedValues!.Should().ContainKey("dynamic_msg");
        var val = visual.LastRenderedValues!["dynamic_msg"];
        val.Should().Match(s => s == "Miłego dnia!" || s == "Świetnie dziś wyglądasz!");
    }

    [Fact]
    public void FieldEditItem_IsDynamic_and_summary_work_properly()
    {
        var dynamicFields = new DynamicFieldService();
        var loc = new FakeLocalization();
        var roles = new List<RoleOption>
        {
            new(LabelFieldRole.Product, "Etykieta"),
            new(LabelFieldRole.PrintVariable, "Zmienna"),
            new(LabelFieldRole.TypeConstant, "Stała"),
            new(LabelFieldRole.Dynamic, "Dynamiczna")
        };

        var field = new LabelField
        {
            Key = "greeting",
            DisplayName = "Powitanie",
            Role = LabelFieldRole.Dynamic,
            DefaultValue = "{\"kind\":\"RandomText\",\"options\":[\"Cześć!\",\"Dzień dobry!\"]}"
        };

        var item = FieldEditItem.FromField(field, "Powitanie", string.Empty, roles, dynamicFields, loc);

        item.IsDynamic.Should().BeTrue();
        item.IsTypeConstant.Should().BeFalse();
        item.DynamicRuleSummary.Should().Contain("2");
    }
}
