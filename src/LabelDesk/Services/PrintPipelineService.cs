using LabelDesk.Models;

namespace LabelDesk.Services;

public sealed class PrintPipelineService : IPrintPipelineService
{
    private readonly IProductRepository _products;
    private readonly IProductTypeRepository _types;
    private readonly ILabelPdfExportService _visualRenderer;
    private readonly IPrinterService _printer;
    private readonly ISettingsStore _settings;
    private readonly IPrintHistoryRepository _history;
    private readonly IBarcodeService _barcodes;
    private readonly IDynamicFieldService _dynamicFields;
    private readonly IAppLog _log;

    public PrintPipelineService(
        IProductRepository products,
        IProductTypeRepository types,
        IPrinterService printer,
        ISettingsStore settings,
        IPrintHistoryRepository history,
        IBarcodeService barcodes,
        IAppLog log,
        IDynamicFieldService? dynamicFields = null,
        ILabelPdfExportService? visualRenderer = null)
    {
        _products = products;
        _types = types;
        _visualRenderer = visualRenderer ?? new LabelPdfExportService(barcodes);
        _printer = printer;
        _settings = settings;
        _history = history;
        _barcodes = barcodes;
        _dynamicFields = dynamicFields ?? new DynamicFieldService();
        _log = log;
    }

    public async Task<Result<PrintHistoryEntry>> PrintByBarcodeAsync(
        string barcode,
        int quantity,
        IReadOnlyDictionary<string, string>? overrides = null,
        bool saveOverridesToProduct = false,
        CancellationToken cancellationToken = default)
    {
        var job = new PrintJob
        {
            Barcode = barcode,
            Quantity = quantity,
            SaveOverridesToProduct = saveOverridesToProduct
        };

        if (overrides is not null)
        {
            foreach (var pair in overrides)
                job.FieldValues[pair.Key] = pair.Value;
        }

        return await PrintJobAsync(job, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Result<PrintHistoryEntry>> PrintJobAsync(PrintJob job, CancellationToken cancellationToken = default)
    {
        var settings = _settings.Load();
        var entry = new PrintHistoryEntry
        {
            Barcode = job.Barcode,
            Quantity = Math.Clamp(job.Quantity <= 0 ? settings.DefaultCopies : job.Quantity, 1, 9999),
            PrinterName = settings.PrinterName,
            PrintedAtUtc = DateTimeOffset.UtcNow
        };

        try
        {
            var normalized = _barcodes.Normalize(job.Barcode);
            if (normalized.IsFailure)
            {
                entry.Status = PrintStatus.Failed;
                entry.ErrorMessage = normalized.Error;
                await _history.AddAsync(entry, cancellationToken).ConfigureAwait(false);
                return Result.Failure<PrintHistoryEntry>(normalized.Error ?? ErrorKeys.InvalidBarcode);
            }

            var product = await _products.GetByBarcodeAsync(normalized.Value, cancellationToken).ConfigureAwait(false);
            if (product is null)
            {
                entry.Status = PrintStatus.Failed;
                entry.ErrorMessage = ErrorKeys.ProductNotFound;
                await _history.AddAsync(entry, cancellationToken).ConfigureAwait(false);
                return Result.Failure<PrintHistoryEntry>(ErrorKeys.ProductNotFound);
            }

            var type = await _types.GetByIdAsync(product.TypeId, cancellationToken).ConfigureAwait(false);
            if (type is null)
            {
                entry.Status = PrintStatus.Failed;
                entry.ErrorMessage = ErrorKeys.TypeNotFound;
                await _history.AddAsync(entry, cancellationToken).ConfigureAwait(false);
                return Result.Failure<PrintHistoryEntry>(ErrorKeys.TypeNotFound);
            }

            var layout = await _types.GetLayoutAsync(type.Id, cancellationToken).ConfigureAwait(false);
            if (layout is null || layout.Rows.Count == 0)
            {
                entry.Status = PrintStatus.Failed;
                entry.ErrorMessage = ErrorKeys.LayoutMissing;
                await _history.AddAsync(entry, cancellationToken).ConfigureAwait(false);
                return Result.Failure<PrintHistoryEntry>(ErrorKeys.LayoutMissing);
            }

            var values = MergeValues(product, type, job.FieldValues);
            entry.ProductName = product.Name;
            entry.TypeId = product.TypeId;
            entry.Barcode = product.Barcode;
            entry.FieldValues = new Dictionary<string, string>(job.FieldValues, StringComparer.OrdinalIgnoreCase);

            if (job.SaveOverridesToProduct && job.FieldValues.Count > 0)
            {
                foreach (var pair in job.FieldValues)
                {
                    var field = type.Fields.FirstOrDefault(f =>
                        string.Equals(f.Key, pair.Key, StringComparison.OrdinalIgnoreCase));
                    if (field is null || field.Role == LabelFieldRole.TypeConstant)
                        continue;
                    product.Fields[pair.Key] = pair.Value;
                    if (string.Equals(pair.Key, "name", StringComparison.OrdinalIgnoreCase))
                        product.Name = pair.Value;
                }

                var save = await _products.SaveAsync(product, cancellationToken).ConfigureAwait(false);
                if (save.IsFailure)
                    _log.Warn($"Printed but failed to save product overrides: {save.Error}");
            }

            if (string.IsNullOrWhiteSpace(settings.PrinterName))
            {
                entry.Status = PrintStatus.Failed;
                entry.ErrorMessage = ErrorKeys.NoPrinter;
                await _history.AddAsync(entry, cancellationToken).ConfigureAwait(false);
                return Result.Failure<PrintHistoryEntry>(ErrorKeys.NoPrinter);
            }

            var fieldLabels = LabelFieldDisplay.LabelsFromFields(type.Fields);
            var engine = _printer.DetectEngine(settings.PrinterName);
            PrintResult print;

            if (engine == PrinterEngineType.ZplRaw)
            {
                // Same WPF raster as PDF/preview → ^GFA: Polish glyphs and spacing stay 1:1 on thermal.
                var zpl = WpfUi.Invoke(() =>
                    _visualRenderer.RenderZplGraphic(layout, settings.LabelSize, values, entry.Quantity, fieldLabels));
                print = await _printer.PrintRawAsync(settings.PrinterName, zpl, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                print = await _printer.PrintDocumentAsync(settings.PrinterName, layout, settings.LabelSize, values, entry.Quantity, fieldLabels, cancellationToken).ConfigureAwait(false);
            }

            if (!print.Success)
            {
                entry.Status = PrintStatus.Failed;
                entry.ErrorMessage = string.IsNullOrWhiteSpace(print.ErrorMessage) ? ErrorKeys.PrintFailed : print.ErrorMessage;
                await _history.AddAsync(entry, cancellationToken).ConfigureAwait(false);
                return Result.Failure<PrintHistoryEntry>(entry.ErrorMessage);
            }

            entry.Status = PrintStatus.Success;
            await _history.AddAsync(entry, cancellationToken).ConfigureAwait(false);
            return Result.Success(entry);
        }
        catch (Exception ex)
        {
            _log.Error("Print pipeline failed.", ex);
            entry.Status = PrintStatus.Failed;
            entry.ErrorMessage = ErrorKeys.PrintPipeline;
            await _history.AddAsync(entry, cancellationToken).ConfigureAwait(false);
            return Result.Failure<PrintHistoryEntry>(ErrorKeys.PrintPipeline);
        }
    }

    private Dictionary<string, string> MergeValues(
        Product product,
        ProductType type,
        Dictionary<string, string> overrides)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var field in type.Fields)
        {
            if (field.Role == LabelFieldRole.Dynamic)
            {
                var ruleSpec = type.Constants.TryGetValue(field.Key, out var constRule) && !string.IsNullOrWhiteSpace(constRule)
                    ? constRule
                    : field.DefaultValue;
                values[field.Key] = _dynamicFields.Evaluate(field, ruleSpec);
            }
            else if (field.Role == LabelFieldRole.TypeConstant)
            {
                if (type.Constants.TryGetValue(field.Key, out var constant) && !string.IsNullOrWhiteSpace(constant))
                    values[field.Key] = constant;
                else if (!string.IsNullOrWhiteSpace(field.DefaultValue))
                    values[field.Key] = field.DefaultValue!;
            }
            else if (product.Fields.TryGetValue(field.Key, out var productValue))
            {
                values[field.Key] = productValue;
            }
            else if (!string.IsNullOrWhiteSpace(field.DefaultValue))
            {
                values[field.Key] = field.DefaultValue!;
            }
        }

        values["barcode"] = product.Barcode;
        values["name"] = product.Name;

        foreach (var pair in overrides)
            values[pair.Key] = pair.Value;

        foreach (var pair in type.Constants)
        {
            var field = type.Fields.FirstOrDefault(f => string.Equals(f.Key, pair.Key, StringComparison.OrdinalIgnoreCase));
            if (field?.Role != LabelFieldRole.Dynamic)
                values.TryAdd(pair.Key, pair.Value);
        }

        return values;
    }
}
