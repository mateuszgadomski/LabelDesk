using CommunityToolkit.Mvvm.Input;

namespace LabelDesk.ViewModels;

public partial class HelpViewModel
{
    public void ReloadData()
    {
        var lang = _localization.CurrentLanguage;
        _allTopics = _helpContent.GetGuideTopics(lang).ToList();

        WhatsNewReleases.Clear();
        foreach (var release in _helpContent.GetWhatsNewReleases(lang))
        {
            WhatsNewReleases.Add(release);
        }
        SelectedWhatsNewRelease = WhatsNewReleases.FirstOrDefault();

        ApplyFilter();
    }

    partial void OnSearchFilterChanged(string value)
    {
        ApplyFilter();
        OnPropertyChanged(nameof(HasSearchFilter));
    }

    [RelayCommand]
    private void ClearSearch()
    {
        SearchFilter = string.Empty;
    }

    private void ApplyFilter()
    {
        var prevId = SelectedTopic?.Id;
        var query = (SearchFilter ?? string.Empty).Trim();

        FilteredTopics.Clear();
        foreach (var topic in _allTopics)
        {
            if (string.IsNullOrWhiteSpace(query)
                || topic.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                || topic.Summary.Contains(query, StringComparison.OrdinalIgnoreCase)
                || topic.Category.Contains(query, StringComparison.OrdinalIgnoreCase)
                || topic.ShortTag.Contains(query, StringComparison.OrdinalIgnoreCase)
                || topic.Steps.Any(s => s.Title.Contains(query, StringComparison.OrdinalIgnoreCase) || s.Description.Contains(query, StringComparison.OrdinalIgnoreCase))
                || topic.Shortcuts.Any(s => s.KeyCombo.Contains(query, StringComparison.OrdinalIgnoreCase) || s.Description.Contains(query, StringComparison.OrdinalIgnoreCase)))
            {
                FilteredTopics.Add(topic);
            }
        }

        SelectedTopic = FilteredTopics.FirstOrDefault(t => t.Id == prevId)
                        ?? FilteredTopics.FirstOrDefault();

        UpdateSearchResultsText();
        OnPropertyChanged(nameof(SearchResultsCount));
    }

    public void OpenSection(HelpSection section)
    {
        if (SelectedSection == section)
        {
            if (IsDocumentSection)
                ReloadMarkdown();
            return;
        }

        SelectedSection = section;
    }

    partial void OnSelectedSectionChanged(HelpSection value)
    {
        OnPropertyChanged(nameof(IsGuideSelected));
        OnPropertyChanged(nameof(IsWhatsNewSelected));
        OnPropertyChanged(nameof(IsChangelogSelected));
        OnPropertyChanged(nameof(IsSecuritySelected));
        OnPropertyChanged(nameof(IsLicenseSelected));
        OnPropertyChanged(nameof(IsDocumentSection));

        if (IsDocumentSection)
        {
            ReloadMarkdown();
        }
    }

    [RelayCommand]
    private void SelectGuide() => OpenSection(HelpSection.Guide);

    [RelayCommand]
    private void SelectWhatsNew() => OpenSection(HelpSection.WhatsNew);

    [RelayCommand]
    private void SelectChangelog() => OpenSection(HelpSection.Changelog);

    [RelayCommand]
    private void SelectSecurity() => OpenSection(HelpSection.Security);

    [RelayCommand]
    private void SelectLicense() => OpenSection(HelpSection.License);

    public void Reload()
    {
        ReloadData();
        ReloadMarkdown();
    }
}
