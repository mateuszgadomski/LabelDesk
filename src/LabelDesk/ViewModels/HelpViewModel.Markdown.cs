using System.IO;
using System.Windows.Documents;
using LabelDesk.Services;

namespace LabelDesk.ViewModels;

public partial class HelpViewModel
{
    public void ReloadMarkdown()
    {
        if (!IsDocumentSection)
            return;

        try
        {
            var lang = _localization.CurrentLanguage.StartsWith("pl", StringComparison.OrdinalIgnoreCase) ? "pl" : "en";
            var path = ResolveDocPath(SelectedSection, lang);
            if (path is null)
            {
                Status.ErrorKey(_localization, "Help.NotFound");
                Document = HelpMarkdownRenderer.CreateThemedDocument(_localization.Get("Help.Unavailable"));
                NotifyStatus();
                return;
            }

            var markdown = File.ReadAllText(path);
            Document = HelpMarkdownRenderer.MarkdownToFlowDocument(
                markdown,
                changelogTimeline: SelectedSection == HelpSection.Changelog);
            Status.Info(Path.GetFileName(path));
            NotifyStatus();
        }
        catch (Exception ex)
        {
            _log.Error("Failed to load help document.", ex);
            Status.ErrorKey(_localization, "Help.LoadFailed");
            Document = HelpMarkdownRenderer.CreateThemedDocument(_localization.Get("Help.LoadFailed"));
            NotifyStatus();
        }
    }

    private static string? ResolveDocPath(HelpSection section, string lang)
    {
        var names = section switch
        {
            HelpSection.Changelog => lang == "pl"
                ? new[] { "CHANGELOG.pl.md", "CHANGELOG.md" }
                : new[] { "CHANGELOG.en.md", "CHANGELOG.md" },
            HelpSection.Security => lang == "pl"
                ? new[] { "SECURITY.pl.md", "SECURITY.en.md", "SECURITY.md" }
                : new[] { "SECURITY.en.md", "SECURITY.md" },
            HelpSection.License => lang == "pl"
                ? new[] { "LICENSE.pl.md", "LICENSE.en.md", "LICENSE" }
                : new[] { "LICENSE.en.md", "LICENSE" },
            _ => new[] { $"USER_GUIDE.{lang}.md", "USER_GUIDE.en.md" }
        };

        foreach (var fileName in names)
        {
            foreach (var candidate in CandidatePaths(fileName, includeRepoRoot: section == HelpSection.License))
            {
                if (File.Exists(candidate))
                    return candidate;
            }
        }

        // Root SECURITY.md for GitHub-style EN
        if (section == HelpSection.Security && lang == "en")
        {
            foreach (var candidate in CandidatePaths("SECURITY.md", includeRepoRoot: true))
            {
                if (File.Exists(candidate))
                    return candidate;
            }
        }

        return null;
    }

    private static IEnumerable<string> CandidatePaths(string fileName, bool includeRepoRoot = false)
    {
        yield return Path.Combine(AppContext.BaseDirectory, "Docs", fileName);
        yield return Path.Combine(AppContext.BaseDirectory, fileName);
        yield return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Docs", fileName));
        yield return Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "Docs", fileName));
        if (includeRepoRoot)
        {
            yield return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", fileName));
            yield return Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), fileName));
        }
    }
}
