using System.Globalization;
using System.IO;
using System.Text.Json;

namespace LabelDesk.Services;

/// <summary>
/// Loads EN/PL strings from Localization/{lang}/*.json (one file per UI area).
/// </summary>
public sealed class LocalizationService : ILocalizationService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private readonly Dictionary<string, Dictionary<string, string>> _catalogs;
    private string _language = "en";

    public LocalizationService()
    {
        _catalogs = LoadAll();
    }

    public event EventHandler? LanguageChanged;

    public string CurrentLanguage => _language;

    public void SetLanguage(string language)
    {
        language = string.IsNullOrWhiteSpace(language) ? "en" : language.Trim().ToLowerInvariant();
        if (!_catalogs.ContainsKey(language))
            language = "en";

        if (string.Equals(_language, language, StringComparison.OrdinalIgnoreCase))
            return;

        _language = language;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo(language);
            CultureInfo.CurrentCulture = new CultureInfo(language);
        }
        catch
        {
        }

        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    public string Get(string key)
    {
        if (_catalogs.TryGetValue(_language, out var map) && map.TryGetValue(key, out var value))
            return value;
        if (_catalogs.TryGetValue("en", out var en) && en.TryGetValue(key, out var fallback))
            return fallback;
        return key;
    }

    public string Get(string key, params object[] args)
    {
        try
        {
            return string.Format(CultureInfo.CurrentCulture, Get(key), args);
        }
        catch (FormatException)
        {
            return Get(key);
        }
    }

    public string GetFieldLabel(string fieldKey, string? fallback = null)
    {
        var key = $"Field.{fieldKey}";
        var value = Get(key);
        if (!string.Equals(value, key, StringComparison.Ordinal))
            return value;
        return string.IsNullOrWhiteSpace(fallback) ? fieldKey : fallback;
    }

    public string LocalizeMessage(string? messageOrKey)
    {
        if (string.IsNullOrWhiteSpace(messageOrKey))
            return Get(ErrorKeys.Generic);

        var trimmed = messageOrKey.Trim();

        // Prefer an exact catalog hit in the current language (or EN fallback via Get).
        var fromKey = Get(trimmed);
        if (!string.Equals(fromKey, trimmed, StringComparison.Ordinal))
            return fromKey;

        // Map old English prose stored in history / older builds.
        if (LegacyEnglishErrors.TryGetValue(trimmed, out var mappedKey))
        {
            var mapped = Get(mappedKey);
            if (!string.Equals(mapped, mappedKey, StringComparison.Ordinal))
                return mapped;
        }

        // Unknown key or forgotten translation: never show a raw key to the operator.
        return Get(ErrorKeys.Generic);
    }

    private static Dictionary<string, Dictionary<string, string>> LoadAll()
    {
        var catalogs = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var lang in new[] { "en", "pl" })
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var root in ResolveLocalizationRoots())
            {
                var dir = Path.Combine(root, lang);
                if (!Directory.Exists(dir))
                    continue;

                foreach (var file in Directory.EnumerateFiles(dir, "*.json"))
                {
                    try
                    {
                        var json = File.ReadAllText(file);
                        var partial = JsonSerializer.Deserialize<Dictionary<string, string>>(json, JsonOptions);
                        if (partial is null)
                            continue;
                        foreach (var pair in partial)
                            map[pair.Key] = pair.Value;
                    }
                    catch
                    {
                        // Keep loading other files; missing/corrupt area file should not crash startup.
                    }
                }
            }

            catalogs[lang] = map;
        }

        return catalogs;
    }

    private static IEnumerable<string> ResolveLocalizationRoots()
    {
        yield return Path.Combine(AppContext.BaseDirectory, "Localization");
        yield return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Localization"));
        yield return Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "src", "LabelDesk", "Localization"));
    }

    private static readonly Dictionary<string, string> LegacyEnglishErrors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Product not found."] = ErrorKeys.ProductNotFound,
        ["Product type not found."] = ErrorKeys.TypeNotFound,
        ["Label layout missing."] = ErrorKeys.LayoutMissing,
        ["No printer selected."] = ErrorKeys.NoPrinter,
        ["Print failed."] = ErrorKeys.PrintFailed,
        ["Print pipeline failed."] = ErrorKeys.PrintPipeline,
        ["Invalid barcode."] = ErrorKeys.InvalidBarcode,
        ["Barcode is empty."] = ErrorKeys.BarcodeEmpty,
        ["Unsupported or invalid barcode."] = ErrorKeys.InvalidBarcode,
        ["Barcode is required."] = ErrorKeys.BarcodeRequired,
        ["Could not save product."] = ErrorKeys.SaveProduct,
        ["Could not delete product."] = ErrorKeys.DeleteProduct,
        ["Type id is required."] = ErrorKeys.TypeIdRequired,
        ["Could not save product type."] = ErrorKeys.SaveType,
        ["Could not delete product type."] = ErrorKeys.DeleteType,
        ["Could not save layout."] = ErrorKeys.SaveLayout,
        ["Could not export the label PDF."] = ErrorKeys.ExportPdf,
        ["Could not save settings."] = ErrorKeys.SaveSettings,
        ["Could not initialize application data."] = ErrorKeys.Bootstrap
    };
}
