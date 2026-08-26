using System.Collections.ObjectModel;
using System.Windows.Documents;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.ViewModels;

public partial class HelpViewModel : ObservableObject, IPageChrome
{
    private readonly ILocalizationService _localization;
    private readonly IHelpContentService _helpContent;
    private readonly IAppLog _log;

    private List<HelpTopicItem> _allTopics = [];

    public HelpViewModel(
        ILocalizationService localization,
        IAppLog log,
        IHelpContentService? helpContent = null)
    {
        _localization = localization;
        _log = log;
        _helpContent = helpContent ?? new HelpContentService();

        _localization.LanguageChanged += (_, _) =>
        {
            RefreshLabels();
            ReloadData();
            ReloadMarkdown();
        };

        RefreshLabels();
        ReloadData();
        ReloadMarkdown();
    }

    public UiStatus Status { get; } = new();

    public ObservableCollection<HelpTopicItem> FilteredTopics { get; } = [];
    public ObservableCollection<WhatsNewReleaseItem> WhatsNewReleases { get; } = [];

    [ObservableProperty] private HelpTopicItem? _selectedTopic;
    [ObservableProperty] private WhatsNewReleaseItem? _selectedWhatsNewRelease;
    [ObservableProperty] private string _searchFilter = string.Empty;
    [ObservableProperty] private FlowDocument _document = new();
    [ObservableProperty] private HelpSection _selectedSection = HelpSection.Guide;
    [ObservableProperty] private string _pageTitle = string.Empty;
    [ObservableProperty] private string _guideTabLabel = string.Empty;
    [ObservableProperty] private string _whatsNewTabLabel = string.Empty;
    [ObservableProperty] private string _changelogTabLabel = string.Empty;
    [ObservableProperty] private string _securityTabLabel = string.Empty;
    [ObservableProperty] private string _licenseTabLabel = string.Empty;
    [ObservableProperty] private string _searchPlaceholder = string.Empty;
    [ObservableProperty] private string _searchResultsText = string.Empty;
    [ObservableProperty] private string _stepsTitle = string.Empty;
    [ObservableProperty] private string _shortcutsTitle = string.Empty;
    [ObservableProperty] private string _tipsTitle = string.Empty;
    [ObservableProperty] private string _featuresTitle = string.Empty;
    [ObservableProperty] private string _howToUseTitle = string.Empty;
    [ObservableProperty] private string _operatorTipsTitle = string.Empty;

    public string StatusMessage => Status.Message;
    public bool IsStatusError => Status.IsError;

    public bool IsGuideSelected => SelectedSection == HelpSection.Guide;
    public bool IsWhatsNewSelected => SelectedSection == HelpSection.WhatsNew;
    public bool IsChangelogSelected => SelectedSection == HelpSection.Changelog;
    public bool IsSecuritySelected => SelectedSection == HelpSection.Security;
    public bool IsLicenseSelected => SelectedSection == HelpSection.License;
    public bool IsDocumentSection => IsChangelogSelected || IsSecuritySelected || IsLicenseSelected;

    public bool HasSearchFilter => !string.IsNullOrWhiteSpace(SearchFilter);
    public int SearchResultsCount => FilteredTopics.Count;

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

    private void NotifyStatus()
    {
        OnPropertyChanged(nameof(StatusMessage));
        OnPropertyChanged(nameof(IsStatusError));
        OnPropertyChanged(nameof(ChromeStatusMessage));
        OnPropertyChanged(nameof(ChromeIsStatusError));
    }
}
