using System.Collections.Concurrent;
using System.IO;
using System.Text.Json;
using LabelDesk.Models;

namespace LabelDesk.Services;

public interface IHelpContentService
{
    IReadOnlyList<HelpTopicItem> GetGuideTopics(string language);
    IReadOnlyList<WhatsNewReleaseItem> GetWhatsNewReleases(string language);
}

/// <summary>
/// Loads Help guide topics and What's New releases from HelpContent/{lang}/*.json.
/// </summary>
public sealed class HelpContentService : IHelpContentService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private readonly ConcurrentDictionary<string, LangPack> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly IAppLog? _log;

    public HelpContentService()
        : this(null)
    {
    }

    public HelpContentService(IAppLog? log)
    {
        _log = log;
    }

    public IReadOnlyList<HelpTopicItem> GetGuideTopics(string language)
        => Resolve(language).Topics;

    public IReadOnlyList<WhatsNewReleaseItem> GetWhatsNewReleases(string language)
        => Resolve(language).Releases;

    private LangPack Resolve(string language)
    {
        var lang = NormalizeLanguage(language);
        return _cache.GetOrAdd(lang, LoadLanguage);
    }

    private LangPack LoadLanguage(string language)
    {
        var topics = LoadTopics(language);
        var releases = LoadReleases(language);

        if (topics.Count == 0 && !string.Equals(language, "en", StringComparison.OrdinalIgnoreCase))
            topics = LoadTopics("en");
        if (releases.Count == 0 && !string.Equals(language, "en", StringComparison.OrdinalIgnoreCase))
            releases = LoadReleases("en");

        return new LangPack(topics, releases);
    }

    private IReadOnlyList<HelpTopicItem> LoadTopics(string language)
    {
        var path = ResolveContentPath(language, "guide-topics.json");
        if (path is null)
            return [];

        try
        {
            var json = File.ReadAllText(path);
            var file = JsonSerializer.Deserialize<GuideTopicsFile>(json, JsonOptions);
            return file?.Topics is { Count: > 0 } list ? list : [];
        }
        catch (Exception ex)
        {
            _log?.Warn($"HelpContent: failed to load guide topics ({language}): {ex.Message}");
            return [];
        }
    }

    private IReadOnlyList<WhatsNewReleaseItem> LoadReleases(string language)
    {
        var path = ResolveContentPath(language, "whats-new.json");
        if (path is null)
            return [];

        try
        {
            var json = File.ReadAllText(path);
            var file = JsonSerializer.Deserialize<WhatsNewFile>(json, JsonOptions);
            return file?.Releases is { Count: > 0 } list ? list : [];
        }
        catch (Exception ex)
        {
            _log?.Warn($"HelpContent: failed to load what's new ({language}): {ex.Message}");
            return [];
        }
    }

    private static string? ResolveContentPath(string language, string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "HelpContent", language, fileName);
        return File.Exists(path) ? path : null;
    }

    private static string NormalizeLanguage(string language)
    {
        if (string.IsNullOrWhiteSpace(language))
            return "en";
        language = language.Trim();
        if (language.StartsWith("pl", StringComparison.OrdinalIgnoreCase))
            return "pl";
        return "en";
    }

    private sealed record LangPack(
        IReadOnlyList<HelpTopicItem> Topics,
        IReadOnlyList<WhatsNewReleaseItem> Releases);

    private sealed class GuideTopicsFile
    {
        public List<HelpTopicItem> Topics { get; set; } = [];
    }

    private sealed class WhatsNewFile
    {
        public List<WhatsNewReleaseItem> Releases { get; set; } = [];
    }
}
