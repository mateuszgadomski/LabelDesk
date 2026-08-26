using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.ViewModels;

public partial class ManageViewModel : ObservableObject, IPageChrome
{
    private readonly IProductRepository _products;
    private readonly IProductTypeRepository _types;
    private readonly ILocalizationService _localization;
    private readonly IAppLog _log;
    private readonly IPrintPipelineService? _printPipeline;
    private readonly ILabelPdfExportService? _pdfExport;
    private readonly IFileDialogService? _fileDialogs;
    private readonly ISettingsStore? _settings;
    private readonly IConfirmationDialogService _confirmation;
    private readonly INavigationService? _navigation;
    private List<Product> _allProducts = [];
    private List<ProductListItem> _allProductItems = [];
    private bool _suppressFilterApply;

    public ManageViewModel(
        IProductRepository products,
        IProductTypeRepository types,
        ILocalizationService localization,
        IAppLog log,
        IPrintPipelineService? printPipeline = null,
        ILabelPdfExportService? pdfExport = null,
        IFileDialogService? fileDialogs = null,
        ISettingsStore? settings = null,
        IConfirmationDialogService? confirmation = null,
        INavigationService? navigation = null)
    {
        _products = products;
        _types = types;
        _localization = localization;
        _log = log;
        _printPipeline = printPipeline;
        _pdfExport = pdfExport;
        _fileDialogs = fileDialogs;
        _settings = settings;
        _confirmation = confirmation ?? new ConfirmationDialogService(localization);
        _navigation = navigation;
        _localization.LanguageChanged += (_, _) =>
        {
            RefreshLabels();
            RebuildTypeFilters(keepSelection: true);
            ApplyFilters();
        };
        RefreshLabels();
    }

    public ObservableCollection<ProductListItem> Products { get; } = [];
    public ObservableCollection<ProductType> Types { get; } = [];
    public ObservableCollection<TypeFilterOption> TypeFilters { get; } = [];

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private TypeFilterOption? _selectedTypeFilter;
    [ObservableProperty] private ProductListItem? _selectedProduct;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _isStatusError;
    [ObservableProperty] private bool _isEditorOpen;
    [ObservableProperty] private ProductEditorViewModel? _editor;
    [ObservableProperty] private string _pageTitle = string.Empty;
    [ObservableProperty] private string _searchPlaceholder = string.Empty;
    [ObservableProperty] private string _searchButton = string.Empty;
    [ObservableProperty] private string _addLabel = string.Empty;
    [ObservableProperty] private string _importLabel = string.Empty;
    [ObservableProperty] private string _cloneLabel = string.Empty;
    [ObservableProperty] private string _editLabel = string.Empty;
    [ObservableProperty] private string _deleteLabel = string.Empty;
    [ObservableProperty] private string _printLabel = string.Empty;
    [ObservableProperty] private string _exportPdfLabel = string.Empty;
    [ObservableProperty] private string _colActions = string.Empty;
    [ObservableProperty] private string _saveLabel = string.Empty;
    [ObservableProperty] private string _cancelLabel = string.Empty;
    [ObservableProperty] private string _productTitle = string.Empty;
    [ObservableProperty] private string _colId = string.Empty;
    [ObservableProperty] private string _colBarcode = string.Empty;
    [ObservableProperty] private string _colName = string.Empty;
    [ObservableProperty] private string _colType = string.Empty;
    [ObservableProperty] private string _barcodeLabel = string.Empty;
    [ObservableProperty] private string _nameLabel = string.Empty;
    [ObservableProperty] private string _allTypesLabel = string.Empty;
    [ObservableProperty] private string _typesFilterLabel = string.Empty;

    public string ChromeTitle => PageTitle;
    public string ChromeDescription => string.Empty;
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

    [RelayCommand]
    private void NavigateToImport()
    {
        _navigation?.Navigate("Import");
    }

    public void RefreshLabels()
    {
        PageTitle = _localization.Get("Manage.Title");
        SearchPlaceholder = _localization.Get("Manage.Search");
        SearchButton = _localization.Get("Manage.SearchButton");
        AddLabel = _localization.Get("Manage.Add");
        ImportLabel = _localization.Get("Nav.Import");
        CloneLabel = _localization.Get("Manage.Clone");
        EditLabel = _localization.Get("Manage.Edit");
        DeleteLabel = _localization.Get("Manage.Delete");
        PrintLabel = _localization.Get("Manage.Print");
        ExportPdfLabel = _localization.Get("Manage.ExportPdf");
        ColActions = _localization.Get("Manage.ColActions");
        SaveLabel = _localization.Get("Manage.Save");
        CancelLabel = _localization.Get("Manage.Cancel");
        ProductTitle = _localization.Get("Manage.Product");
        ColId = _localization.Get("Manage.ColId");
        ColBarcode = _localization.Get("Manage.ColBarcode");
        ColName = _localization.Get("Manage.ColName");
        ColType = _localization.Get("Manage.ColType");
        BarcodeLabel = _localization.GetFieldLabel("barcode");
        NameLabel = _localization.GetFieldLabel("name");
        AllTypesLabel = _localization.Get("Manage.AllTypes");
        TypesFilterLabel = _localization.Get("Manage.FilterType");

        if (Editor is not null)
            Editor.RefreshFieldLabels(_localization);
    }

    public async Task RefreshAsync()
    {
        try
        {
            Types.Clear();
            foreach (var type in await _types.GetAllAsync())
                Types.Add(type);

            await ReloadProductsAsync();
        }
        catch (Exception ex)
        {
            _log.Error("Failed to refresh products.", ex);
            SetStatus(_localization.Get("Error.Generic"), isError: true);
        }
    }

    private void SetStatus(string message, bool isError = false)
    {
        IsStatusError = isError;
        StatusMessage = message;
    }

    private async Task ReloadProductsAsync()
    {
        _allProducts = (await _products.GetAllAsync()).OrderBy(p => p.Name).ToList();
        var typeLookup = Types.ToDictionary(t => t.Id, t => t.Name, StringComparer.OrdinalIgnoreCase);
        _allProductItems = _allProducts
            .Select((p, idx) => new ProductListItem(
                id: idx + 1,
                product: p,
                typeName: typeLookup.TryGetValue(p.TypeId, out var tn) ? tn : p.TypeId))
            .ToList();

        RebuildTypeFilters(keepSelection: true);
        ApplyFilters();
    }

    private void RebuildTypeFilters(bool keepSelection)
    {
        var selectedId = keepSelection ? SelectedTypeFilter?.Id : null;
        _suppressFilterApply = true;
        TypeFilters.Clear();
        TypeFilters.Add(new TypeFilterOption
        {
            Id = null,
            Name = AllTypesLabel,
            Count = _allProductItems.Count
        });

        foreach (var type in Types.OrderBy(t => t.Name))
        {
            TypeFilters.Add(new TypeFilterOption
            {
                Id = type.Id,
                Name = type.Name,
                Count = _allProductItems.Count(p => string.Equals(p.TypeId, type.Id, StringComparison.OrdinalIgnoreCase))
            });
        }

        SelectedTypeFilter = TypeFilters.FirstOrDefault(f => f.Id == selectedId) ?? TypeFilters.FirstOrDefault();
        _suppressFilterApply = false;
    }

    private void ApplyFilters()
    {
        var query = SearchText?.Trim() ?? string.Empty;
        var isNumeric = int.TryParse(query, out var queryId);

        IEnumerable<ProductListItem> filtered = _allProductItems;

        if (SelectedTypeFilter?.Id is { } typeId)
            filtered = filtered.Where(p => string.Equals(p.TypeId, typeId, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(query))
        {
            filtered = filtered.Where(p =>
                (isNumeric && p.Id == queryId)
                || p.Id.ToString().StartsWith(query, StringComparison.OrdinalIgnoreCase)
                || p.Barcode.Contains(query, StringComparison.OrdinalIgnoreCase)
                || p.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                || p.TypeName.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        var selectedBarcode = SelectedProduct?.Barcode;
        Products.Clear();
        foreach (var item in filtered)
            Products.Add(item);

        SelectedProduct = Products.FirstOrDefault(p => p.Barcode == selectedBarcode) ?? Products.FirstOrDefault();
    }

    public bool HasSelectedProduct => SelectedProduct is not null;

    partial void OnSelectedProductChanged(ProductListItem? value) => OnPropertyChanged(nameof(HasSelectedProduct));

    partial void OnSelectedTypeFilterChanged(TypeFilterOption? value)
    {
        if (!_suppressFilterApply)
            ApplyFilters();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilters();

    [RelayCommand]
    private void Search() => ApplyFilters();

    [RelayCommand]
    private async Task AddAsync()
    {
        ProductType? type = null;
        if (SelectedTypeFilter?.Id is { } typeId)
            type = Types.FirstOrDefault(t => t.Id == typeId);
        type ??= Types.FirstOrDefault();

        if (type is null)
        {
            SetStatus(_localization.Get("Error.NoTypes"), isError: true);
            return;
        }

        Editor = new ProductEditorViewModel(type, new Product { TypeId = type.Id }, isNew: true, _localization, Types);
        IsEditorOpen = true;
        await Task.CompletedTask;
    }

    [RelayCommand]
    private void Clone(ProductListItem? item = null)
    {
        var target = item ?? SelectedProduct;
        if (target is null)
            return;
        SelectedProduct = target;

        var type = Types.FirstOrDefault(t => t.Id == target.TypeId) ?? Types.FirstOrDefault();
        if (type is null)
            return;

        var copy = CloneProduct(target.Product);
        copy.Barcode = !string.IsNullOrWhiteSpace(target.Barcode)
            ? $"{target.Barcode}_copy"
            : string.Empty;
        copy.Name = $"{target.Name} {_localization.Get("Types.CopySuffix")}";

        Editor = new ProductEditorViewModel(type, copy, isNew: true, _localization, Types, canChangeType: false);
        IsEditorOpen = true;
    }

    [RelayCommand]
    private void Edit(ProductListItem? item = null)
    {
        var target = item ?? SelectedProduct;
        if (target is null)
            return;
        SelectedProduct = target;

        var type = Types.FirstOrDefault(t => t.Id == target.TypeId) ?? Types.FirstOrDefault();
        if (type is null)
            return;

        Editor = new ProductEditorViewModel(type, CloneProduct(target.Product), isNew: false, _localization, Types);
        IsEditorOpen = true;
    }

    [RelayCommand]
    private async Task DeleteAsync(ProductListItem? item = null)
    {
        var target = item ?? SelectedProduct;
        if (target is null)
            return;
        SelectedProduct = target;

        var confirm = _confirmation.Confirm(
            _localization.Get("Dialog.ConfirmDeleteTitle"),
            _localization.Get("Dialog.ConfirmDeleteProductMessage", target.Name),
            confirmButtonText: _localization.Get("Dialog.Delete"),
            isDanger: true);
        if (!confirm)
            return;

        var result = await _products.DeleteAsync(target.Barcode);
        SetStatus(
            result.IsSuccess ? _localization.Get("Success.Saved") : _localization.LocalizeMessage(result.Error),
            isError: !result.IsSuccess);
        await RefreshAsync();
    }

    [RelayCommand]
    private async Task PrintAsync(ProductListItem? item = null)
    {
        var target = item ?? SelectedProduct;
        if (target is null || string.IsNullOrWhiteSpace(target.Barcode))
            return;
        SelectedProduct = target;

        if (_printPipeline is null)
        {
            SetStatus(_localization.Get("Error.Generic"), isError: true);
            return;
        }

        try
        {
            var result = await _printPipeline.PrintByBarcodeAsync(target.Barcode, 1);
            if (result.IsSuccess)
            {
                SetStatus(_localization.Get("Manage.PrintSuccess", target.Name), isError: false);
            }
            else
            {
                SetStatus(_localization.LocalizeMessage(result.Error), isError: true);
            }
        }
        catch (Exception ex)
        {
            _log.Error("Failed to print product from manage list.", ex);
            SetStatus(_localization.Get("Error.Generic"), isError: true);
        }
    }

    [RelayCommand]
    private async Task ExportPdfAsync(ProductListItem? item = null)
    {
        var target = item ?? SelectedProduct;
        if (target is null)
            return;
        SelectedProduct = target;

        if (_pdfExport is null || _fileDialogs is null || _settings is null)
        {
            SetStatus(_localization.Get("Error.Generic"), isError: true);
            return;
        }

        try
        {
            var product = target.Product;
            var type = Types.FirstOrDefault(t => string.Equals(t.Id, product.TypeId, StringComparison.OrdinalIgnoreCase))
                ?? await _types.GetByIdAsync(product.TypeId);
            if (type is null)
            {
                SetStatus(_localization.LocalizeMessage(ErrorKeys.TypeNotFound), isError: true);
                return;
            }

            var layout = await _types.GetLayoutAsync(type.Id) ?? new LabelLayout();
            var settings = _settings.Load();
            var printSize = settings.LabelSize ?? new LabelSize();

            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (type.Constants is not null)
            {
                foreach (var (k, v) in type.Constants)
                    values[k] = v;
            }
            if (product.Fields is not null)
            {
                foreach (var (k, v) in product.Fields)
                    values[k] = v;
            }
            values["barcode"] = product.Barcode;
            values["name"] = product.Name;

            var labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (type.Fields is not null)
            {
                foreach (var field in type.Fields)
                {
                    if (!string.IsNullOrWhiteSpace(field.Key))
                        labels[field.Key] = _localization.GetFieldLabel(field.Key, field.DisplayName);
                }
            }

            var pdf = _pdfExport.ExportPdf(layout, printSize, values, labels);
            if (pdf.IsFailure)
            {
                SetStatus(_localization.LocalizeMessage(pdf.Error), isError: true);
                return;
            }

            var suggested = $"{SanitizeFileName(product.Name)}-{product.Barcode}.pdf";
            var path = _fileDialogs.PickSavePdf(suggested);
            if (string.IsNullOrWhiteSpace(path))
                return;

            File.WriteAllBytes(path, pdf.Value);
            SetStatus(_localization.Get("Success.PdfExported"), isError: false);

            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path)
                {
                    UseShellExecute = true
                });
            }
            catch
            {
                // Best-effort open
            }
        }
        catch (Exception ex)
        {
            _log.Error("Failed to export PDF from manage list.", ex);
            SetStatus(_localization.LocalizeMessage(ErrorKeys.ExportPdf), isError: true);
        }
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sb = new StringBuilder();
        foreach (var c in name)
            sb.Append(invalid.Contains(c) ? '_' : c);
        var s = sb.ToString().Trim();
        return string.IsNullOrWhiteSpace(s) ? "label" : s;
    }

    [RelayCommand]
    private async Task SaveEditorAsync()
    {
        if (Editor is null)
            return;

        var product = Editor.ToProduct();

        // If barcode changed on an existing label, remove the old storage record first
        if (!Editor.IsNew
            && !string.IsNullOrWhiteSpace(Editor.OriginalBarcode)
            && !string.Equals(Editor.OriginalBarcode, product.Barcode, StringComparison.OrdinalIgnoreCase))
        {
            await _products.DeleteAsync(Editor.OriginalBarcode);
        }

        var result = await _products.SaveAsync(product);
        if (result.IsSuccess)
        {
            IsEditorOpen = false;
            Editor = null;
            SetStatus(_localization.Get("Success.Saved"));
            await RefreshAsync();
        }
        else
        {
            SetStatus(_localization.LocalizeMessage(result.Error), isError: true);
        }
    }

    public void ResetView()
    {
        IsEditorOpen = false;
        Editor = null;
        SetStatus(string.Empty);
    }

    [RelayCommand]
    private void CancelEditor()
    {
        IsEditorOpen = false;
        Editor = null;
    }

    private static Product CloneProduct(Product source) => new()
    {
        Barcode = source.Barcode,
        Name = source.Name,
        TypeId = source.TypeId,
        UpdatedAtUtc = source.UpdatedAtUtc,
        Fields = new Dictionary<string, string>(source.Fields, StringComparer.OrdinalIgnoreCase)
    };
}

public sealed class TypeFilterOption
{
    public string? Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public int Count { get; init; }
    public string Display => $"{Name} ({Count})";
}

public sealed partial class ProductListItem : ObservableObject
{
    public ProductListItem(int id, Product product, string typeName)
    {
        Id = id;
        Product = product;
        TypeName = typeName;
    }

    public int Id { get; }
    public Product Product { get; }
    public string Barcode => Product.Barcode;
    public string Name => Product.Name;
    public string TypeId => Product.TypeId;
    public string TypeName { get; }
}

public partial class ProductEditorViewModel : ObservableObject
{
    private static readonly HashSet<string> TopLevelKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "barcode",
        "name"
    };

    private readonly ILocalizationService _localization;
    private readonly Product _originalProduct;

    public ProductEditorViewModel(
        ProductType type,
        Product product,
        bool isNew,
        ILocalizationService localization,
        IEnumerable<ProductType>? availableTypes = null,
        bool canChangeType = true)
    {
        _localization = localization;
        _originalProduct = product;
        IsNew = isNew;
        CanChangeType = isNew && canChangeType;
        OriginalBarcode = product.Barcode;
        Barcode = product.Barcode;
        Name = product.Name;
        AvailableTypes = availableTypes?.ToList() ?? [type];
        _selectedType = AvailableTypes.FirstOrDefault(t => string.Equals(t.Id, product.TypeId, StringComparison.OrdinalIgnoreCase))
            ?? AvailableTypes.FirstOrDefault(t => string.Equals(t.Id, type.Id, StringComparison.OrdinalIgnoreCase))
            ?? type;
        _typeId = _selectedType.Id;

        PopulateFields(_selectedType, product);
    }

    public bool IsNew { get; }
    public bool CanChangeType { get; }
    public string OriginalBarcode { get; }
    public IReadOnlyList<ProductType> AvailableTypes { get; }
    public ObservableCollection<FieldValueItem> Fields { get; } = [];

    [ObservableProperty] private ProductType _selectedType;
    [ObservableProperty] private string _barcode = string.Empty;
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private string _typeId = string.Empty;

    public ProductType Type => SelectedType;

    partial void OnSelectedTypeChanged(ProductType value)
    {
        if (value is null)
            return;
        TypeId = value.Id;
        PopulateFields(value, _originalProduct);
    }

    private void PopulateFields(ProductType type, Product product)
    {
        Fields.Clear();
        foreach (var field in type.Fields.Where(f =>
                     f.Role is LabelFieldRole.Product or LabelFieldRole.PrintVariable
                     && !TopLevelKeys.Contains(f.Key)))
        {
            product.Fields.TryGetValue(field.Key, out var value);
            var label = _localization.GetFieldLabel(field.Key, field.DisplayName);
            Fields.Add(new FieldValueItem(field.Key, label, value ?? field.DefaultValue ?? string.Empty));
        }
    }

    public void RefreshFieldLabels(ILocalizationService localization)
    {
        foreach (var field in Fields)
            field.DisplayName = localization.GetFieldLabel(field.Key, field.DisplayName);
    }

    public Product ToProduct()
    {
        var product = new Product
        {
            Barcode = Barcode.Trim(),
            Name = Name.Trim(),
            TypeId = SelectedType?.Id ?? TypeId,
            Fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        };

        foreach (var field in Fields)
            product.Fields[field.Key] = field.Value;

        product.Fields["barcode"] = product.Barcode;
        product.Fields["name"] = product.Name;
        return product;
    }
}

public partial class FieldValueItem : ObservableObject
{
    public FieldValueItem(string key, string displayName, string value)
    {
        Key = key;
        DisplayName = displayName;
        Value = value;
    }

    public string Key { get; }
    [ObservableProperty] private string _displayName;
    [ObservableProperty] private string _value;
}
