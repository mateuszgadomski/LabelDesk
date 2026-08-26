using FluentAssertions;
using LabelDesk.Models;
using LabelDesk.Services;
using LabelDesk.ViewModels;

namespace LabelDesk.Tests;

public class ManageViewModelTests
{
    private class FakeLocalization : ILocalizationService
    {
        public string CurrentLanguage { get; set; } = "pl";
        public event EventHandler? LanguageChanged { add { } remove { } }
        public void SetLanguage(string language) => CurrentLanguage = language;
        public string Get(string key) => key;
        public string Get(string key, params object[] args) => args.Length > 0 ? $"{key}:{string.Join(',', args)}" : key;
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

        public Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Product>>(Products.ToList());

        public Task<Product?> GetByBarcodeAsync(string barcode, CancellationToken ct = default)
            => Task.FromResult(Products.FirstOrDefault(p => p.Barcode == barcode));

        public Task<IReadOnlyList<Product>> SearchAsync(string query, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Product>>(Products.Where(p => p.Name.Contains(query) || p.Barcode.Contains(query)).ToList());

        public Task<Result> SaveAsync(Product product, CancellationToken ct = default)
        {
            Products.RemoveAll(p => p.Barcode == product.Barcode);
            Products.Add(product);
            return Task.FromResult(Result.Success());
        }

        public Task<Result> DeleteAsync(string barcode, CancellationToken ct = default)
        {
            Products.RemoveAll(p => p.Barcode == barcode);
            return Task.FromResult(Result.Success());
        }
    }

    private class FakeTypeRepo : IProductTypeRepository
    {
        public List<ProductType> Types { get; } = [];

        public Task<IReadOnlyList<ProductType>> GetAllAsync(CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<ProductType>>(Types.ToList());

        public Task<ProductType?> GetByIdAsync(string id, CancellationToken ct = default)
            => Task.FromResult(Types.FirstOrDefault(t => t.Id == id));

        public Task<Result> SaveAsync(ProductType type, CancellationToken ct = default)
        {
            Types.RemoveAll(t => t.Id == type.Id);
            Types.Add(type);
            return Task.FromResult(Result.Success());
        }

        public Task<Result> DeleteAsync(string id, CancellationToken ct = default)
        {
            Types.RemoveAll(t => t.Id == id);
            return Task.FromResult(Result.Success());
        }

        public Task<LabelLayout?> GetLayoutAsync(string typeId, CancellationToken cancellationToken = default)
            => Task.FromResult<LabelLayout?>(null);

        public Task<Result> SaveLayoutAsync(string typeId, LabelLayout layout, CancellationToken cancellationToken = default)
            => Task.FromResult(Result.Success());
    }

    [Fact]
    public async Task Products_are_mapped_with_sequential_ids_and_can_be_filtered_by_id()
    {
        var productRepo = new FakeProductRepo();
        var typeRepo = new FakeTypeRepo();
        var loc = new FakeLocalization();
        var log = new FakeLog();

        var type = new ProductType
        {
            Id = "coffee",
            Name = "Kawa",
            Fields =
            [
                new LabelField { Key = "barcode", Role = LabelFieldRole.Product, DisplayName = "Kod" },
                new LabelField { Key = "name", Role = LabelFieldRole.Product, DisplayName = "Nazwa" }
            ]
        };
        typeRepo.Types.Add(type);

        productRepo.Products.Add(new Product { Barcode = "590001", Name = "Arabica", TypeId = "coffee" });
        productRepo.Products.Add(new Product { Barcode = "590002", Name = "Robusta", TypeId = "coffee" });

        var vm = new ManageViewModel(productRepo, typeRepo, loc, log);
        await vm.RefreshAsync();

        vm.Products.Should().HaveCount(2);
        vm.Products[0].Id.Should().Be(1);
        vm.Products[0].Name.Should().Be("Arabica");
        vm.Products[0].TypeName.Should().Be("Kawa");
        vm.Products[1].Id.Should().Be(2);
        vm.Products[1].Name.Should().Be("Robusta");

        // Filter by numeric ID "1"
        vm.SearchText = "1";
        vm.Products.Should().HaveCount(1);
        vm.Products[0].Id.Should().Be(1);
        vm.Products[0].Name.Should().Be("Arabica");
    }

    [Fact]
    public async Task Clone_opens_editor_with_copied_values_and_copy_name()
    {
        var productRepo = new FakeProductRepo();
        var typeRepo = new FakeTypeRepo();
        var loc = new FakeLocalization();
        var log = new FakeLog();

        var type = new ProductType
        {
            Id = "tea",
            Name = "Herbata",
            Fields =
            [
                new LabelField { Key = "barcode", Role = LabelFieldRole.Product, DisplayName = "Kod" },
                new LabelField { Key = "name", Role = LabelFieldRole.Product, DisplayName = "Nazwa" },
                new LabelField { Key = "origin", Role = LabelFieldRole.Product, DisplayName = "Pochodzenie" }
            ]
        };
        typeRepo.Types.Add(type);

        var original = new Product
        {
            Barcode = "590123",
            Name = "Sencha",
            TypeId = "tea",
            Fields = new Dictionary<string, string> { ["origin"] = "Japan" }
        };
        productRepo.Products.Add(original);

        var vm = new ManageViewModel(productRepo, typeRepo, loc, log);
        await vm.RefreshAsync();

        vm.SelectedProduct = vm.Products.First();
        vm.CloneCommand.Execute(null);

        vm.IsEditorOpen.Should().BeTrue();
        vm.Editor.Should().NotBeNull();
        vm.Editor!.IsNew.Should().BeTrue();
        vm.Editor.Barcode.Should().Be("590123_copy");
        vm.Editor.Name.Should().Contain("Sencha");
        vm.Editor.Fields.Should().ContainSingle(f => f.Key == "origin" && f.Value == "Japan");
    }

    [Fact]
    public void ProductEditorViewModel_updates_fields_when_template_changes()
    {
        var loc = new FakeLocalization();
        var coffeeType = new ProductType
        {
            Id = "coffee",
            Name = "Kawa",
            Fields =
            [
                new LabelField { Key = "roast", Role = LabelFieldRole.Product, DisplayName = "Palenie" }
            ]
        };
        var teaType = new ProductType
        {
            Id = "tea",
            Name = "Herbata",
            Fields =
            [
                new LabelField { Key = "brew_temp", Role = LabelFieldRole.Product, DisplayName = "Temp. parzenia" }
            ]
        };

        var editor = new ProductEditorViewModel(coffeeType, new Product(), isNew: true, loc, [coffeeType, teaType]);
        editor.Fields.Should().ContainSingle(f => f.Key == "roast");

        // Change template to tea
        editor.SelectedType = teaType;
        editor.Fields.Should().ContainSingle(f => f.Key == "brew_temp");
    }

    [Fact]
    public async Task Editing_product_barcode_updates_barcode_and_removes_old_record()
    {
        var productRepo = new FakeProductRepo();
        var typeRepo = new FakeTypeRepo();
        var loc = new FakeLocalization();
        var log = new FakeLog();

        var type = new ProductType
        {
            Id = "tea",
            Name = "Herbata",
            Fields =
            [
                new LabelField { Key = "barcode", Role = LabelFieldRole.Product, DisplayName = "Kod" },
                new LabelField { Key = "name", Role = LabelFieldRole.Product, DisplayName = "Nazwa" }
            ]
        };
        typeRepo.Types.Add(type);

        productRepo.Products.Add(new Product { Barcode = "OLD123", Name = "Matcha", TypeId = "tea" });

        var vm = new ManageViewModel(productRepo, typeRepo, loc, log);
        await vm.RefreshAsync();

        vm.SelectedProduct = vm.Products.First();
        vm.EditCommand.Execute(null);

        vm.IsEditorOpen.Should().BeTrue();
        vm.Editor!.Barcode = "NEW456";
        await vm.SaveEditorCommand.ExecuteAsync(null);

        vm.IsEditorOpen.Should().BeFalse();
        productRepo.Products.Should().ContainSingle(p => p.Barcode == "NEW456");
        productRepo.Products.Should().NotContain(p => p.Barcode == "OLD123");
    }

    [Fact]
    public async Task Cloning_product_locks_template_selection()
    {
        var productRepo = new FakeProductRepo();
        var typeRepo = new FakeTypeRepo();
        var loc = new FakeLocalization();
        var log = new FakeLog();

        var type1 = new ProductType { Id = "tea", Name = "Herbata" };
        var type2 = new ProductType { Id = "coffee", Name = "Kawa" };
        typeRepo.Types.AddRange([type1, type2]);
        productRepo.Products.Add(new Product { Barcode = "PROD1", Name = "Matcha", TypeId = "tea" });

        var vm = new ManageViewModel(productRepo, typeRepo, loc, log);
        await vm.RefreshAsync();

        vm.SelectedProduct = vm.Products.First();
        vm.CloneCommand.Execute(null);

        vm.IsEditorOpen.Should().BeTrue();
        vm.Editor.Should().NotBeNull();
        vm.Editor!.IsNew.Should().BeTrue();
        vm.Editor.CanChangeType.Should().BeFalse();
        vm.Editor.SelectedType.Id.Should().Be("tea");
    }

    private class FakePrintPipeline : IPrintPipelineService
    {
        public List<(string Barcode, int Quantity)> Printed { get; } = [];

        public Task<Result<PrintHistoryEntry>> PrintByBarcodeAsync(
            string barcode,
            int quantity,
            IReadOnlyDictionary<string, string>? overrides = null,
            bool saveOverridesToProduct = false,
            CancellationToken cancellationToken = default)
        {
            Printed.Add((barcode, quantity));
            var entry = new PrintHistoryEntry
            {
                Id = Guid.NewGuid(),
                Barcode = barcode,
                ProductName = "Sample",
                Quantity = quantity,
                Status = PrintStatus.Success
            };
            return Task.FromResult(Result<PrintHistoryEntry>.Success(entry));
        }

        public Task<Result<PrintHistoryEntry>> PrintJobAsync(PrintJob job, CancellationToken cancellationToken = default)
            => PrintByBarcodeAsync(job.Barcode, job.Quantity, job.FieldValues, job.SaveOverridesToProduct, cancellationToken);
    }

    private class FakePdfExport : ILabelPdfExportService
    {
        public bool Called { get; private set; }

        public Result<byte[]> ExportPdf(
            LabelLayout layout,
            LabelSize printSize,
            IReadOnlyDictionary<string, string> values,
            IReadOnlyDictionary<string, string>? fieldLabels = null)
        {
            Called = true;
            return Result<byte[]>.Success([0x25, 0x50, 0x44, 0x46]); // %PDF
        }

        public System.Windows.Media.DrawingVisual RenderVisual(
            LabelLayout layout,
            LabelSize printSize,
            IReadOnlyDictionary<string, string> values,
            IReadOnlyDictionary<string, string>? fieldLabels = null,
            int widthPx = 0,
            int heightPx = 0) => new();

        public System.Windows.Media.Imaging.BitmapSource RenderBitmap(
            LabelLayout layout,
            LabelSize printSize,
            IReadOnlyDictionary<string, string> values,
            IReadOnlyDictionary<string, string>? fieldLabels = null,
            int widthPx = 0,
            int heightPx = 0) => System.Windows.Media.Imaging.BitmapSource.Create(
                1, 1, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, new byte[4], 4);

        public string RenderZplGraphic(
            LabelLayout layout,
            LabelSize printSize,
            IReadOnlyDictionary<string, string> values,
            int quantity = 1,
            IReadOnlyDictionary<string, string>? fieldLabels = null) => "^XA^GFA,1,1,1,00^XZ";
    }

    private class FakeFileDialogs : IFileDialogService
    {
        public string? ChosenPath { get; set; }
        public string? PickSavePdf(string suggestedFileName) => ChosenPath;
        public string? OpenFileDialog(string filter, string? defaultExt = null) => ChosenPath;
        public string? SaveFileDialog(string suggestedFileName, string filter, string? defaultExt = null) => ChosenPath;
    }

    private class FakeSettingsStore : ISettingsStore
    {
        public AppSettings Settings { get; set; } = new();
        public AppSettings Load() => Settings;
        public Result Save(AppSettings settings)
        {
            Settings = settings;
            return Result.Success();
        }
    }

    [Fact]
    public async Task PrintCommand_executes_print_pipeline_for_selected_product()
    {
        var productRepo = new FakeProductRepo();
        var typeRepo = new FakeTypeRepo();
        var loc = new FakeLocalization();
        var log = new FakeLog();
        var pipeline = new FakePrintPipeline();

        var type = new ProductType { Id = "coffee", Name = "Kawa" };
        typeRepo.Types.Add(type);
        productRepo.Products.Add(new Product { Barcode = "590123", Name = "Espresso", TypeId = "coffee" });

        var vm = new ManageViewModel(productRepo, typeRepo, loc, log, printPipeline: pipeline);
        await vm.RefreshAsync();

        vm.SelectedProduct = vm.Products.First();
        await vm.PrintCommand.ExecuteAsync(null);

        pipeline.Printed.Should().ContainSingle(p => p.Barcode == "590123" && p.Quantity == 1);
        vm.IsStatusError.Should().BeFalse();
        vm.StatusMessage.Should().Contain("Espresso");
    }

    [Fact]
    public async Task ExportPdfCommand_generates_and_saves_pdf_file()
    {
        var productRepo = new FakeProductRepo();
        var typeRepo = new FakeTypeRepo();
        var loc = new FakeLocalization();
        var log = new FakeLog();
        var pdfExport = new FakePdfExport();
        var fileDialogs = new FakeFileDialogs();
        var settingsStore = new FakeSettingsStore();

        var type = new ProductType { Id = "coffee", Name = "Kawa" };
        typeRepo.Types.Add(type);
        productRepo.Products.Add(new Product { Barcode = "590999", Name = "Latte", TypeId = "coffee" });

        var tempPdf = Path.Combine(Path.GetTempPath(), $"labeldesk_test_{Guid.NewGuid():N}.pdf");
        fileDialogs.ChosenPath = tempPdf;

        try
        {
            var vm = new ManageViewModel(
                productRepo,
                typeRepo,
                loc,
                log,
                pdfExport: pdfExport,
                fileDialogs: fileDialogs,
                settings: settingsStore);
            await vm.RefreshAsync();

            vm.SelectedProduct = vm.Products.First();
            await vm.ExportPdfCommand.ExecuteAsync(null);

            pdfExport.Called.Should().BeTrue();
            File.Exists(tempPdf).Should().BeTrue();
            File.ReadAllBytes(tempPdf).Should().StartWith([0x25, 0x50, 0x44, 0x46]);
            vm.IsStatusError.Should().BeFalse();
            vm.StatusMessage.Should().Be("Success.PdfExported");
        }
        finally
        {
            if (File.Exists(tempPdf))
                File.Delete(tempPdf);
        }
    }
}
