using System.Diagnostics;
using LabelDesk.Models;

namespace LabelDesk.Services;

public interface IProductImportService
{
    Task<ImportSummary> ExecuteImportAsync(
        string typeId,
        ParsedTableData data,
        IReadOnlyList<ImportColumnMapping> mappings,
        DuplicateStrategy duplicateStrategy,
        IProgress<ImportProgressInfo>? progress = null,
        CancellationToken ct = default);
}

public sealed class ProductImportService : IProductImportService
{
    private readonly IProductRepository _productRepository;
    private readonly IBarcodeService _barcodeService;
    private readonly ITextExtractionEngine _extractionEngine;

    public ProductImportService(
        IProductRepository productRepository,
        IBarcodeService barcodeService,
        ITextExtractionEngine extractionEngine)
    {
        _productRepository = productRepository;
        _barcodeService = barcodeService;
        _extractionEngine = extractionEngine;
    }

    public async Task<ImportSummary> ExecuteImportAsync(
        string typeId,
        ParsedTableData data,
        IReadOnlyList<ImportColumnMapping> mappings,
        DuplicateStrategy duplicateStrategy,
        IProgress<ImportProgressInfo>? progress = null,
        CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var rowResults = new List<ImportRowResult>();
        var importedCount = 0;
        var updatedCount = 0;
        var skippedCount = 0;
        var errorCount = 0;

        var barcodeMapping = mappings.FirstOrDefault(m => string.Equals(m.TargetFieldKey, "barcode", StringComparison.OrdinalIgnoreCase));
        var nameMapping = mappings.FirstOrDefault(m => string.Equals(m.TargetFieldKey, "name", StringComparison.OrdinalIgnoreCase));
        var customFieldMappings = mappings
            .Where(m => !string.Equals(m.TargetFieldKey, "barcode", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(m.TargetFieldKey, "name", StringComparison.OrdinalIgnoreCase))
            .ToList();

        for (var i = 0; i < data.Rows.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var rowNumber = i + 1;
            var rowDict = data.Rows[i];

            // Extract Barcode
            var rawBarcode = GetRawValue(rowDict, barcodeMapping?.SourceColumnName);
            var extractedBarcode = barcodeMapping is not null
                ? _extractionEngine.Extract(rawBarcode, barcodeMapping.Rule)
                : rawBarcode;

            var normalizedBarcodeRes = _barcodeService.Normalize(extractedBarcode);
            if (!normalizedBarcodeRes.IsSuccess || string.IsNullOrWhiteSpace(normalizedBarcodeRes.Value))
            {
                errorCount++;
                rowResults.Add(new ImportRowResult
                {
                    RowNumber = rowNumber,
                    Barcode = extractedBarcode,
                    Success = false,
                    ErrorMessage = $"Nieprawidłowy kod kreskowy: '{extractedBarcode}' (wiersz {rowNumber})"
                });
                continue;
            }
            var barcode = normalizedBarcodeRes.Value;

            // Extract Name
            var rawName = GetRawValue(rowDict, nameMapping?.SourceColumnName);
            var extractedName = nameMapping is not null
                ? _extractionEngine.Extract(rawName, nameMapping.Rule)
                : rawName;

            if (string.IsNullOrWhiteSpace(extractedName))
            {
                errorCount++;
                rowResults.Add(new ImportRowResult
                {
                    RowNumber = rowNumber,
                    Barcode = barcode,
                    Name = extractedName,
                    Success = false,
                    ErrorMessage = $"Brak nazwy etykiety (wiersz {rowNumber})"
                });
                continue;
            }

            // Extract Custom Fields
            var fieldValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var mapping in customFieldMappings)
            {
                if (mapping.IsTypeConstant)
                    continue;

                if (string.IsNullOrWhiteSpace(mapping.SourceColumnName) && string.IsNullOrWhiteSpace(mapping.Rule.FallbackValue))
                    continue;

                var rawVal = GetRawValue(rowDict, mapping.SourceColumnName);
                var val = _extractionEngine.Extract(rawVal, mapping.Rule);
                fieldValues[mapping.TargetFieldKey] = val;
            }

            // Check existing product
            var existing = await _productRepository.GetByBarcodeAsync(barcode, ct);
            if (existing is not null)
            {
                if (duplicateStrategy == DuplicateStrategy.Skip)
                {
                    skippedCount++;
                    rowResults.Add(new ImportRowResult
                    {
                        RowNumber = rowNumber,
                        Barcode = barcode,
                        Name = extractedName,
                        Success = true,
                        Skipped = true,
                        ErrorMessage = "Pominięto (kod już istnieje w bazie)"
                    });
                    continue;
                }

                if (duplicateStrategy == DuplicateStrategy.Error)
                {
                    errorCount++;
                    rowResults.Add(new ImportRowResult
                    {
                        RowNumber = rowNumber,
                        Barcode = barcode,
                        Name = extractedName,
                        Success = false,
                        ErrorMessage = $"Duplikat kodu kreskowego: '{barcode}' (wiersz {rowNumber})"
                    });
                    continue;
                }

                // Update strategy
                existing.TypeId = typeId;
                existing.Name = extractedName;
                foreach (var kvp in fieldValues)
                    existing.Fields[kvp.Key] = kvp.Value;
                existing.UpdatedAtUtc = DateTimeOffset.UtcNow;

                var saveRes = await _productRepository.SaveAsync(existing, ct);
                if (saveRes.IsSuccess)
                {
                    updatedCount++;
                    rowResults.Add(new ImportRowResult
                    {
                        RowNumber = rowNumber,
                        Barcode = barcode,
                        Name = extractedName,
                        Success = true,
                        Updated = true
                    });
                }
                else
                {
                    errorCount++;
                    rowResults.Add(new ImportRowResult
                    {
                        RowNumber = rowNumber,
                        Barcode = barcode,
                        Name = extractedName,
                        Success = false,
                        ErrorMessage = $"Błąd zapisu: {saveRes.Error}"
                    });
                }
            }
            else
            {
                // Create new product
                var newProduct = new Product
                {
                    Barcode = barcode,
                    TypeId = typeId,
                    Name = extractedName,
                    Fields = fieldValues,
                    UpdatedAtUtc = DateTimeOffset.UtcNow
                };

                var saveRes = await _productRepository.SaveAsync(newProduct, ct);
                if (saveRes.IsSuccess)
                {
                    importedCount++;
                    rowResults.Add(new ImportRowResult
                    {
                        RowNumber = rowNumber,
                        Barcode = barcode,
                        Name = extractedName,
                        Success = true
                    });
                }
                else
                {
                    errorCount++;
                    rowResults.Add(new ImportRowResult
                    {
                        RowNumber = rowNumber,
                        Barcode = barcode,
                        Name = extractedName,
                        Success = false,
                        ErrorMessage = $"Błąd zapisu: {saveRes.Error}"
                    });
                }
            }

            progress?.Report(new ImportProgressInfo
            {
                CurrentRow = rowNumber,
                TotalRows = data.Rows.Count,
                CurrentItemName = extractedName
            });
        }

        sw.Stop();
        return new ImportSummary
        {
            TotalRows = data.Rows.Count,
            ImportedCount = importedCount,
            UpdatedCount = updatedCount,
            SkippedCount = skippedCount,
            ErrorCount = errorCount,
            Duration = sw.Elapsed,
            RowResults = rowResults
        };
    }

    private static string GetRawValue(IReadOnlyDictionary<string, string> row, string? columnName)
    {
        if (string.IsNullOrWhiteSpace(columnName))
            return string.Empty;

        return row.TryGetValue(columnName, out var val) ? val : string.Empty;
    }
}

