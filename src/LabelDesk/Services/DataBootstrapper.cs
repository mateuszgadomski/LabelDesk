using System.IO;
using System.Text.Json;
using LabelDesk.Models;

namespace LabelDesk.Services;

public sealed class DataBootstrapper : IDataBootstrapper
{
    private readonly IDataPathService _paths;
    private readonly ISettingsStore _settings;
    private readonly IAppLog _log;

    public DataBootstrapper(IDataPathService paths, ISettingsStore settings, IAppLog log)
    {
        _paths = paths;
        _settings = settings;
        _log = log;
    }

    public Result EnsureSeeded()
    {
        try
        {
            _paths.EnsureFolders();

            if (!File.Exists(_paths.SettingsFilePath))
            {
                var save = _settings.Save(new AppSettings { DataFolder = _paths.RootDataFolder });
                if (save.IsFailure)
                    return save;
            }

            return Result.Success();
        }
        catch (Exception ex)
        {
            _log.Error("Bootstrap failed.", ex);
            return Result.Failure(ErrorKeys.Bootstrap);
        }
    }

    private void RepairTeaType(string typePath)
    {
        try
        {
            var json = File.ReadAllText(typePath);
            var type = JsonSerializer.Deserialize<ProductType>(json, JsonOptions.Default);
            if (type?.Fields is null)
                return;

            var deduped = DeduplicateFields(type.Fields);
            var seed = CreateTeaType();
            if (!HasDuplicateKeys(type.Fields) && deduped.Count == seed.Fields.Count)
            {
                if (deduped.Count != type.Fields.Count)
                {
                    type.Fields = deduped;
                    File.WriteAllText(typePath, JsonSerializer.Serialize(type, JsonOptions.Default));
                }

                return;
            }

            // Preserve constant values where keys match.
            foreach (var field in seed.Fields.Where(f => f.Role == LabelFieldRole.TypeConstant))
            {
                if (type.Constants.TryGetValue(field.Key, out var value) && !string.IsNullOrWhiteSpace(value))
                    field.DefaultValue = value;
                var existing = deduped.FirstOrDefault(f =>
                    string.Equals(f.Key, field.Key, StringComparison.OrdinalIgnoreCase));
                if (existing is not null && !string.IsNullOrWhiteSpace(existing.DefaultValue))
                    field.DefaultValue = existing.DefaultValue;
            }

            type.Fields = seed.Fields;
            type.Constants = seed.Fields
                .Where(f => f.Role == LabelFieldRole.TypeConstant)
                .ToDictionary(f => f.Key, f => f.DefaultValue ?? string.Empty, StringComparer.OrdinalIgnoreCase);
            File.WriteAllText(typePath, JsonSerializer.Serialize(type, JsonOptions.Default));
            _log.Info("Repaired Tea type fields to seed set.");
        }
        catch (Exception ex)
        {
            _log.Warn($"Could not repair type fields at {typePath}: {ex.Message}");
        }
    }

    private void RepairTeaLayout(string layoutPath)
    {
        try
        {
            var json = File.ReadAllText(layoutPath);
            var layout = JsonSerializer.Deserialize<LabelLayout>(json, JsonOptions.Default);
            if (layout is null)
                return;
            layout.Normalize();
            var seed = CreateTeaLayout();
            if (layout.Rows.Count == 0
                || layout.Rows.Count != seed.Rows.Count
                || layout.Rows.All(r => string.IsNullOrWhiteSpace(r.Name)))
            {
                File.WriteAllText(layoutPath, JsonSerializer.Serialize(seed, JsonOptions.Default));
                _log.Info("Repaired Tea layout to named seed rows.");
                return;
            }

            File.WriteAllText(layoutPath, JsonSerializer.Serialize(layout, JsonOptions.Default));
        }
        catch (Exception ex)
        {
            _log.Warn($"Could not repair Tea layout: {ex.Message}");
        }
    }

    private static bool HasDuplicateKeys(IEnumerable<LabelField> fields)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in fields)
        {
            if (string.IsNullOrWhiteSpace(field.Key))
                continue;
            if (!seen.Add(field.Key.Trim()))
                return true;
        }

        return false;
    }

    public static List<LabelField> DeduplicateFields(IEnumerable<LabelField> fields)
    {
        var result = new List<LabelField>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in fields)
        {
            if (string.IsNullOrWhiteSpace(field.Key) || !seen.Add(field.Key.Trim()))
                continue;
            result.Add(field);
        }

        return result;
    }

    public static ProductType CreateTeaType() => new()
    {
        Id = "Tea",
        Name = "Tea",
        LayoutFileName = "layout.json",
        Constants = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase),
        Fields =
        [
            ..CreateSystemFields(),
            new LabelField { Key = "composition", DisplayName = "Composition", Role = LabelFieldRole.Product, DataType = FieldDataType.String, SortOrder = 2 },
            new LabelField { Key = "weight", DisplayName = "Weight", Role = LabelFieldRole.PrintVariable, DataType = FieldDataType.String, DefaultValue = "100 g", SortOrder = 3 },
            new LabelField { Key = "expiryDate", DisplayName = "Expiry date", Role = LabelFieldRole.PrintVariable, DataType = FieldDataType.Date, SortOrder = 4 },
            new LabelField { Key = "batchNumber", DisplayName = "Batch number", Role = LabelFieldRole.PrintVariable, DataType = FieldDataType.String, SortOrder = 5 },
            new LabelField { Key = "producer", DisplayName = "Producer", Role = LabelFieldRole.TypeConstant, DataType = FieldDataType.String, DefaultValue = "LabelDesk Samples", SortOrder = 6 }
        ]
    };

    /// <summary>Minimal field set for a new operator-created template (no sample Tea extras).</summary>
    public static List<LabelField> CreateSystemFields() =>
    [
        new LabelField { Key = "barcode", DisplayName = "Barcode", Role = LabelFieldRole.Product, DataType = FieldDataType.Barcode, Required = true, SortOrder = 0 },
        new LabelField { Key = "name", DisplayName = "Name", Role = LabelFieldRole.Product, DataType = FieldDataType.String, Required = true, SortOrder = 1 }
    ];

    public static LabelLayout CreateTeaLayout()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 100,
            DesignDpi = 203,
            MarginPercent = LabelLayout.DefaultMarginPercent,
            MarginTopPercent = LabelLayout.DefaultMarginPercent,
            MarginBottomPercent = LabelLayout.DefaultMarginPercent,
            MarginLeftPercent = LabelLayout.DefaultMarginPercent,
            MarginRightPercent = LabelLayout.DefaultMarginPercent,
            RowGapPercent = 2,
            ColumnGapPercent = LabelLayout.DefaultGapPercent,
            Rows =
            [
                NamedRow("Title", 5, 10, Col("name", LayoutElementKind.Text, 22, LabelTextAlignment.Center)),
                NamedRow("Composition", 16, 12, Col("composition", LayoutElementKind.Text, 12, LabelTextAlignment.Left)),
                NamedRow("Weight / expiry", 30, 9, LabelLayout.DefaultGapPercent,
                    Col("weight", LayoutElementKind.Text, 14, LabelTextAlignment.Left),
                    Col("expiryDate", LayoutElementKind.Text, 14, LabelTextAlignment.Right)),
                NamedRow("Batch", 42, 8, Col("batchNumber", LayoutElementKind.Text, 12, LabelTextAlignment.Left)),
                NamedRow("Producer", 52, 8, Col("producer", LayoutElementKind.Text, 12, LabelTextAlignment.Center)),
                NamedRow("Barcode", 64, 28, Col("barcode", LayoutElementKind.Barcode, 10, LabelTextAlignment.Center, showHri: true))
            ]
        };
        layout.Normalize();
        return layout;
    }

    private static LayoutRow NamedRow(string name, double y, double h, params LayoutElement[] cols) =>
        NamedRow(name, y, h, LabelLayout.DefaultGapPercent, cols);

    private static LayoutRow NamedRow(string name, double y, double h, double gap, params LayoutElement[] cols) => new()
    {
        Name = name,
        YPercent = y,
        HeightPercent = h,
        GapPercent = gap,
        Columns = cols.ToList()
    };

    private static LayoutRow Row(double y, double h, params LayoutElement[] cols) =>
        NamedRow(string.Empty, y, h, cols);

    private static LayoutRow Row(double y, double h, double gap, params LayoutElement[] cols) =>
        NamedRow(string.Empty, y, h, gap, cols);

    private static LayoutElement Col(
        string fieldKey,
        LayoutElementKind kind,
        double font,
        LabelTextAlignment align,
        bool showHri = true) => new()
    {
        FieldKey = fieldKey,
        Kind = kind,
        FontSizePt = font,
        Alignment = align,
        ShowHumanReadable = showHri,
        MarginPercent = 0
    };

    public static Product CreateSampleProduct() => new()
    {
        Barcode = "5901234567893",
        TypeId = "Tea",
        Name = "Earl Grey",
        UpdatedAtUtc = DateTimeOffset.UtcNow,
        Fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["barcode"] = "5901234567893",
            ["name"] = "Earl Grey",
            ["composition"] = "Black tea, bergamot aroma",
            ["weight"] = "100 g",
            ["expiryDate"] = "2026-12-31",
            ["batchNumber"] = "B-100"
        }
    };

    public static Dictionary<string, string> CreateSampleValues(ProductType? type = null)
    {
        var sample = CreateSampleProduct();
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["barcode"] = sample.Barcode,
            ["name"] = sample.Name,
            ["composition"] = "Black tea, bergamot aroma",
            ["weight"] = "100 g",
            ["expiryDate"] = "2026-12-31",
            ["batchNumber"] = "B-100"
        };

        foreach (var pair in sample.Fields)
            map[pair.Key] = pair.Value;

        if (type is not null)
        {
            foreach (var field in type.Fields)
            {
                if (!string.IsNullOrWhiteSpace(field.DefaultValue))
                    map[field.Key] = field.DefaultValue!;
                if (field.Role == LabelFieldRole.TypeConstant)
                {
                    if (type.Constants.TryGetValue(field.Key, out var c))
                        map[field.Key] = c;
                    else if (!string.IsNullOrWhiteSpace(field.DefaultValue))
                        map[field.Key] = field.DefaultValue!;
                    else
                        map[field.Key] = string.Empty;
                }
            }
        }

        return map;
    }
}
