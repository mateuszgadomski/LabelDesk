using FluentAssertions;
using LabelDesk.Models;
using LabelDesk.Services;
using Xunit;

namespace LabelDesk.Tests;

public class ProductImportServiceTests
{
    private sealed class InMemoryProductRepository : IProductRepository
    {
        public readonly Dictionary<string, Product> Products = new(StringComparer.OrdinalIgnoreCase);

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

    [Fact]
    public async Task ExecuteImport_ImportsNewProductsSuccessfully()
    {
        var repo = new InMemoryProductRepository();
        var barcodeService = new BarcodeService();
        var engine = new TextExtractionEngine();
        var service = new ProductImportService(repo, barcodeService, engine);

        var data = new ParsedTableData
        {
            Columns = ["EAN", "Nazwa", "Opis"],
            Rows =
            [
                new Dictionary<string, string> { ["EAN"] = "5901234567890", ["Nazwa"] = "Herbata Czarna Malinowa", ["Opis"] = "Skład: herbata, malina" },
                new Dictionary<string, string> { ["EAN"] = "5909876543210", ["Nazwa"] = "Herbata Zielona Jaśmin", ["Opis"] = "Skład: zielona herbata, jaśmin" }
            ]
        };

        var mappings = new List<ImportColumnMapping>
        {
            new() { TargetFieldKey = "barcode", SourceColumnName = "EAN", Rule = new TextExtractionRule() },
            new() { TargetFieldKey = "name", SourceColumnName = "Nazwa", Rule = new TextExtractionRule() },
            new()
            {
                TargetFieldKey = "composition",
                SourceColumnName = "Opis",
                Rule = new TextExtractionRule { RuleType = ExtractionRuleType.AfterText, StartMarker = "Skład:" }
            },
            new()
            {
                TargetFieldKey = "weight",
                SourceColumnName = string.Empty,
                Rule = new TextExtractionRule { RuleType = ExtractionRuleType.FixedValue, FallbackValue = "50g" }
            }
        };

        var summary = await service.ExecuteImportAsync("tea", data, mappings, DuplicateStrategy.Update);

        summary.TotalRows.Should().Be(2);
        summary.ImportedCount.Should().Be(2);
        summary.ErrorCount.Should().Be(0);
        repo.Products.Should().HaveCount(2);

        var product1 = repo.Products["5901234567890"];
        product1.Name.Should().Be("Herbata Czarna Malinowa");
        product1.TypeId.Should().Be("tea");
        product1.Fields["composition"].Should().Be("herbata, malina");
        product1.Fields["weight"].Should().Be("50g");
    }

    [Fact]
    public async Task ExecuteImport_WithDuplicateStrategyUpdate_UpdatesExistingProduct()
    {
        var repo = new InMemoryProductRepository();
        repo.Products["5901234567890"] = new Product
        {
            Barcode = "5901234567890",
            TypeId = "tea",
            Name = "Stara Nazwa",
            Fields = new Dictionary<string, string> { ["composition"] = "Stary skład" }
        };

        var barcodeService = new BarcodeService();
        var engine = new TextExtractionEngine();
        var service = new ProductImportService(repo, barcodeService, engine);

        var data = new ParsedTableData
        {
            Columns = ["EAN", "Nazwa", "Skład"],
            Rows =
            [
                new Dictionary<string, string> { ["EAN"] = "5901234567890", ["Nazwa"] = "Nowa Nazwa Malinowa", ["Skład"] = "Nowy skład z owocami" }
            ]
        };

        var mappings = new List<ImportColumnMapping>
        {
            new() { TargetFieldKey = "barcode", SourceColumnName = "EAN" },
            new() { TargetFieldKey = "name", SourceColumnName = "Nazwa" },
            new() { TargetFieldKey = "composition", SourceColumnName = "Skład" }
        };

        var summary = await service.ExecuteImportAsync("tea", data, mappings, DuplicateStrategy.Update);

        summary.UpdatedCount.Should().Be(1);
        summary.ImportedCount.Should().Be(0);
        repo.Products["5901234567890"].Name.Should().Be("Nowa Nazwa Malinowa");
        repo.Products["5901234567890"].Fields["composition"].Should().Be("Nowy skład z owocami");
    }

    [Fact]
    public async Task ExecuteImport_WithDuplicateStrategySkip_PreservesExistingProduct()
    {
        var repo = new InMemoryProductRepository();
        repo.Products["5901234567890"] = new Product
        {
            Barcode = "5901234567890",
            TypeId = "tea",
            Name = "Oryginalna Nazwa",
            Fields = new Dictionary<string, string>()
        };

        var barcodeService = new BarcodeService();
        var engine = new TextExtractionEngine();
        var service = new ProductImportService(repo, barcodeService, engine);

        var data = new ParsedTableData
        {
            Columns = ["EAN", "Nazwa"],
            Rows =
            [
                new Dictionary<string, string> { ["EAN"] = "5901234567890", ["Nazwa"] = "Próba Nadpisania" }
            ]
        };

        var mappings = new List<ImportColumnMapping>
        {
            new() { TargetFieldKey = "barcode", SourceColumnName = "EAN" },
            new() { TargetFieldKey = "name", SourceColumnName = "Nazwa" }
        };

        var summary = await service.ExecuteImportAsync("tea", data, mappings, DuplicateStrategy.Skip);

        summary.SkippedCount.Should().Be(1);
        summary.ImportedCount.Should().Be(0);
        repo.Products["5901234567890"].Name.Should().Be("Oryginalna Nazwa");
    }

    [Fact]
    public async Task ExecuteImport_ReportsErrorsForInvalidBarcode()
    {
        var repo = new InMemoryProductRepository();
        var barcodeService = new BarcodeService();
        var engine = new TextExtractionEngine();
        var service = new ProductImportService(repo, barcodeService, engine);

        var data = new ParsedTableData
        {
            Columns = ["EAN", "Nazwa"],
            Rows =
            [
                new Dictionary<string, string> { ["EAN"] = "", ["Nazwa"] = "Produkt Z Błędem" }
            ]
        };

        var mappings = new List<ImportColumnMapping>
        {
            new() { TargetFieldKey = "barcode", SourceColumnName = "EAN" },
            new() { TargetFieldKey = "name", SourceColumnName = "Nazwa" }
        };

        var summary = await service.ExecuteImportAsync("tea", data, mappings, DuplicateStrategy.Update);

        summary.TotalRows.Should().Be(1);
        summary.ErrorCount.Should().Be(1);
        summary.ImportedCount.Should().Be(0);
        summary.RowResults[0].Success.Should().BeFalse();
    }

    [Fact]
    public async Task ExecuteImport_IgnoresTypeConstantFields_DoesNotImportFromFile()
    {
        var repo = new InMemoryProductRepository();
        var barcodeService = new BarcodeService();
        var engine = new TextExtractionEngine();
        var service = new ProductImportService(repo, barcodeService, engine);

        var data = new ParsedTableData
        {
            Columns = ["EAN", "Nazwa", "Origin"],
            Rows =
            [
                new Dictionary<string, string> { ["EAN"] = "5901234567890", ["Nazwa"] = "Herbata", ["Origin"] = "Chiny" }
            ]
        };

        var mappings = new List<ImportColumnMapping>
        {
            new() { TargetFieldKey = "barcode", SourceColumnName = "EAN" },
            new() { TargetFieldKey = "name", SourceColumnName = "Nazwa" },
            new()
            {
                TargetFieldKey = "origin",
                SourceColumnName = "Origin",
                IsTypeConstant = true,
                ConstantValue = "Polska"
            }
        };

        var summary = await service.ExecuteImportAsync("tea", data, mappings, DuplicateStrategy.Update);

        summary.ImportedCount.Should().Be(1);
        var product = repo.Products["5901234567890"];
        product.Fields.Should().NotContainKey("origin"); // Constant fields are not in product fields
    }

    private sealed class StubTypeRepo : IProductTypeRepository
    {
        public List<ProductType> Types { get; } = [];
        public Task<IReadOnlyList<ProductType>> GetAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ProductType>>(Types);
        public Task<ProductType?> GetByIdAsync(string id, CancellationToken ct = default) => Task.FromResult(Types.FirstOrDefault(t => t.Id == id));
        public Task<Result> SaveAsync(ProductType type, CancellationToken ct = default) => Task.FromResult(Result.Success());
        public Task<Result> DeleteAsync(string id, CancellationToken ct = default) => Task.FromResult(Result.Success());
        public Task<LabelLayout?> GetLayoutAsync(string typeId, CancellationToken cancellationToken = default) => Task.FromResult<LabelLayout?>(new LabelLayout());
        public Task<Result> SaveLayoutAsync(string typeId, LabelLayout layout, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success());
    }

    private sealed class StubTableReader : IFileTableReader
    {
        public Task<Result<ParsedTableData>> ReadTableAsync(string filePath, int maxPreviewRows = 0, CancellationToken ct = default) =>
            Task.FromResult(Result<ParsedTableData>.Success(new ParsedTableData()));
    }

    private sealed class StubFileDialog : IFileDialogService
    {
        public string? PickSavePdf(string suggestedFileName) => null;
        public string? OpenFileDialog(string filter, string? defaultExt = null) => null;
        public string? SaveFileDialog(string suggestedFileName, string filter, string? defaultExt = null) => null;
    }

    private sealed class StubNavigation : INavigationService
    {
        public string CurrentViewKey => "Import";
        public event EventHandler<string>? Navigated { add { } remove { } }
        public void Navigate(string viewKey) { }
    }

    [Fact]
    public void ImportViewModel_GoToStep2_DoesNotDuplicateSystemFields()
    {
        var type = new ProductType
        {
            Id = "tea",
            Name = "Tea",
            Fields =
            [
                new LabelField { Key = "barcode", DisplayName = "Barcode", Role = LabelFieldRole.Product },
                new LabelField { Key = "name", DisplayName = "Name", Role = LabelFieldRole.Product },
                new LabelField { Key = "composition", DisplayName = "Composition", Role = LabelFieldRole.Product }
            ]
        };

        var typeRepo = new StubTypeRepo();
        typeRepo.Types.Add(type);

        var vm = new LabelDesk.ViewModels.ImportViewModel(
            typeRepo,
            new StubTableReader(),
            new ProductImportService(new InMemoryProductRepository(), new BarcodeService(), new TextExtractionEngine()),
            new TextExtractionEngine(),
            new BarcodeService(),
            new StubFileDialog(),
            new StubNavigation(),
            new LocalizationService());

        vm.SelectedType = type;
        vm.LoadedTableData = new ParsedTableData
        {
            Columns = ["EAN", "Nazwa", "Skład"],
            Rows = [new Dictionary<string, string> { ["EAN"] = "5901234567890", ["Nazwa"] = "Herbata", ["Skład"] = "Zioła" }]
        };

        vm.ProceedToStep2Command.Execute(null);

        vm.FieldMappings.Should().HaveCount(3);
        vm.FieldMappings.Count(m => m.TargetFieldKey == "barcode").Should().Be(1);
        vm.FieldMappings.Count(m => m.TargetFieldKey == "name").Should().Be(1);
        vm.FieldMappings.Count(m => m.TargetFieldKey == "composition").Should().Be(1);
    }
}
