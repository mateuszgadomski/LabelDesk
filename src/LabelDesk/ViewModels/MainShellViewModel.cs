using System.ComponentModel;
using System.Windows.Input;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LabelDesk.Services;

namespace LabelDesk.ViewModels;

public partial class MainShellViewModel : ObservableObject
{
    private readonly INavigationService _navigation;
    private readonly ILocalizationService _localization;
    private readonly IThemeService _theme;
    private readonly ISettingsStore _settings;
    private readonly DispatcherTimer _chromeStatusTimer;
    private INotifyPropertyChanged? _chromeSource;
    private IPageChrome? _activeStatusSource;
    private string _activeStatusMessage = string.Empty;
    private IPageChrome? _suppressedStatusSource;
    private string _suppressedStatusMessage = string.Empty;

    public MainShellViewModel(
        INavigationService navigation,
        ILocalizationService localization,
        IThemeService theme,
        ISettingsStore settings,
        ManageViewModel manage,
        PrintViewModel print,
        HistoryViewModel history,
        TypesViewModel types,
        LayoutEditorViewModel layout,
        ImportViewModel import,
        HelpViewModel help,
        SettingsViewModel appSettings)
    {
        _navigation = navigation;
        _localization = localization;
        _theme = theme;
        _settings = settings;
        _chromeStatusTimer = new DispatcherTimer();
        _chromeStatusTimer.Tick += OnChromeStatusTimerTick;
        Manage = manage;
        Print = print;
        History = history;
        Types = types;
        Layout = layout;
        Import = import;
        Help = help;
        Settings = appSettings;

        _localization.LanguageChanged += (_, _) => RefreshLabels();
        _navigation.Navigated += (_, key) =>
        {
            CurrentViewKey = key;
            OnPropertyChanged(nameof(CurrentView));
            OnNavigated(key);
            AttachChromeSource();
        };

        Print.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PrintViewModel.IsCompactMode))
                OnPropertyChanged(nameof(IsCompactMode));
        };

        // Nested layout editor status should refresh Types chrome when saving from hub footer.
        Layout.PropertyChanged += (_, e) =>
        {
            if (CurrentViewKey == "Types"
                && e.PropertyName is nameof(LayoutEditorViewModel.StatusMessage)
                    or nameof(LayoutEditorViewModel.IsStatusError)
                    or nameof(LayoutEditorViewModel.IsDirty)
                    or nameof(LayoutEditorViewModel.SaveLabel)
                    or nameof(LayoutEditorViewModel.DirtyHint))
                RefreshChrome();
        };

        RefreshLabels();
        Navigate("Print");
    }

    public ManageViewModel Manage { get; }
    public PrintViewModel Print { get; }
    public HistoryViewModel History { get; }
    public TypesViewModel Types { get; }
    public LayoutEditorViewModel Layout { get; }
    public ImportViewModel Import { get; }
    public HelpViewModel Help { get; }
    public SettingsViewModel Settings { get; }

    public bool IsCompactMode => Print.IsCompactMode && CurrentViewKey == "Print";

    [ObservableProperty] private string _currentViewKey = "Print";
    [ObservableProperty] private string _title = "LabelDesk";
    [ObservableProperty] private string _navManage = "Labels";
    [ObservableProperty] private string _navImport = "Import";
    [ObservableProperty] private string _navPrint = "Print";
    [ObservableProperty] private string _navHistory = "History";
    [ObservableProperty] private string _navTypes = "Templates";
    [ObservableProperty] private string _navHelp = "Help";
    [ObservableProperty] private string _navSettings = "Settings";
    [ObservableProperty] private string _navSectionPrint = "Printing";
    [ObservableProperty] private string _navSectionManage = "Manage";
    [ObservableProperty] private string _navSectionApp = "App";
    [ObservableProperty] private string _tagline = "Local label desk";

    [ObservableProperty] private string _chromeTitle = string.Empty;
    [ObservableProperty] private string _chromeDescription = string.Empty;
    [ObservableProperty] private bool _showChromeBack;
    [ObservableProperty] private string _chromeBackLabel = string.Empty;
    [ObservableProperty] private bool _showChromePrimary;
    [ObservableProperty] private string _chromePrimaryLabel = string.Empty;
    [ObservableProperty] private bool _chromePrimaryEnabled = true;
    [ObservableProperty] private string _chromePrimaryHint = string.Empty;
    [ObservableProperty] private bool _showChromeSecondary;
    [ObservableProperty] private string _chromeSecondaryLabel = string.Empty;
    [ObservableProperty] private bool _showChromeTertiary;
    [ObservableProperty] private string _chromeTertiaryLabel = string.Empty;
    [ObservableProperty] private string _chromeStatusMessage = string.Empty;
    [ObservableProperty] private bool _chromeIsStatusError;

    public ICommand? ChromeBackCommand { get; private set; }
    public ICommand? ChromePrimaryCommand { get; private set; }
    public ICommand? ChromeSecondaryCommand { get; private set; }
    public ICommand? ChromeTertiaryCommand { get; private set; }

    public object CurrentView => CurrentViewKey switch
    {
        "Manage" => Manage,
        "History" => History,
        "Types" => Types,
        "Import" => Import,
        "Help" => Help,
        "Settings" => Settings,
        _ => Print
    };

    [RelayCommand]
    private void Navigate(string viewKey)
    {
        if (string.Equals(viewKey, "Layout", StringComparison.OrdinalIgnoreCase))
        {
            Types.OpenLayoutSection();
            _navigation.Navigate("Types");
            return;
        }

        _navigation.Navigate(viewKey);
    }

    private void OnNavigated(string viewKey)
    {
        if (viewKey == "Manage")
        {
            Manage.ResetView();
            _ = Manage.RefreshAsync();
        }
        if (viewKey == "History")
            _ = History.RefreshAsync();
        if (viewKey == "Types")
        {
            Types.ResetToOverview();
            _ = Types.RefreshAsync();
        }
        if (viewKey == "Import")
        {
            Import.Reset();
            _ = Import.InitializeAsync();
        }
        if (viewKey == "Help")
            Help.Reload();
        if (viewKey == "Settings")
            Settings.Reload();
        if (viewKey == "Print")
        {
            Print.ResetView();
            Print.ApplyInputMode();
            Print.FocusScan();
        }
    }

    public void InitializeTheme()
    {
        var settings = _settings.Load();
        _localization.SetLanguage(settings.Language);
        _theme.Apply(settings);
        RefreshLabels();
        Print.ApplyInputMode();
        Print.FocusScan();
        AttachChromeSource();
    }

    private void AttachChromeSource()
    {
        if (_chromeSource is not null)
            _chromeSource.PropertyChanged -= OnChromeSourceChanged;

        _chromeSource = CurrentView as INotifyPropertyChanged;
        if (_chromeSource is not null)
            _chromeSource.PropertyChanged += OnChromeSourceChanged;

        RefreshChrome();
    }

    private void OnChromeSourceChanged(object? sender, PropertyChangedEventArgs e) => RefreshChrome();

    private void OnChromeStatusTimerTick(object? sender, EventArgs e)
    {
        _chromeStatusTimer.Stop();
        if (_activeStatusSource is null || string.IsNullOrWhiteSpace(_activeStatusMessage))
            return;

        _suppressedStatusSource = _activeStatusSource;
        _suppressedStatusMessage = _activeStatusMessage;
        _activeStatusSource = null;
        _activeStatusMessage = string.Empty;

        ChromeStatusMessage = string.Empty;
        ChromeIsStatusError = false;
    }

    private void RefreshChrome()
    {
        if (CurrentView is not IPageChrome chrome)
        {
            ChromeTitle = string.Empty;
            ChromeDescription = string.Empty;
            ShowChromeBack = false;
            ShowChromePrimary = false;
            ShowChromeSecondary = false;
            ShowChromeTertiary = false;
            ChromePrimaryEnabled = false;
            ChromePrimaryHint = string.Empty;
            ChromeStatusMessage = string.Empty;
            ChromeIsStatusError = false;
            _chromeStatusTimer.Stop();
            _activeStatusSource = null;
            _activeStatusMessage = string.Empty;
            ChromeBackCommand = null;
            ChromePrimaryCommand = null;
            ChromeSecondaryCommand = null;
            ChromeTertiaryCommand = null;
            OnPropertyChanged(nameof(ChromeBackCommand));
            OnPropertyChanged(nameof(ChromePrimaryCommand));
            OnPropertyChanged(nameof(ChromeSecondaryCommand));
            OnPropertyChanged(nameof(ChromeTertiaryCommand));
            return;
        }

        ChromeTitle = chrome.ChromeTitle;
        ChromeDescription = chrome.ChromeDescription;
        ShowChromeBack = chrome.ShowChromeBack;
        ChromeBackLabel = chrome.ChromeBackLabel;
        ChromeBackCommand = chrome.ChromeBackCommand;
        ShowChromePrimary = chrome.ShowChromePrimary;
        ChromePrimaryLabel = chrome.ChromePrimaryLabel;
        ChromePrimaryCommand = chrome.ChromePrimaryCommand;
        ChromePrimaryEnabled = chrome.ChromePrimaryEnabled;
        ChromePrimaryHint = chrome.ChromePrimaryHint;
        ShowChromeSecondary = chrome.ShowChromeSecondary;
        ChromeSecondaryLabel = chrome.ChromeSecondaryLabel;
        ChromeSecondaryCommand = chrome.ChromeSecondaryCommand;
        ShowChromeTertiary = chrome.ShowChromeTertiary;
        ChromeTertiaryLabel = chrome.ChromeTertiaryLabel;
        ChromeTertiaryCommand = chrome.ChromeTertiaryCommand;
        var statusMessage = chrome.ChromeStatusMessage;
        var statusIsError = chrome.ChromeIsStatusError;

        if (string.IsNullOrWhiteSpace(statusMessage))
        {
            _chromeStatusTimer.Stop();
            _activeStatusSource = null;
            _activeStatusMessage = string.Empty;
            _suppressedStatusSource = null;
            _suppressedStatusMessage = string.Empty;
            ChromeStatusMessage = string.Empty;
            ChromeIsStatusError = false;
        }
        else
        {
            if (ReferenceEquals(_suppressedStatusSource, chrome)
                && string.Equals(_suppressedStatusMessage, statusMessage, StringComparison.Ordinal))
            {
                ChromeStatusMessage = string.Empty;
                ChromeIsStatusError = false;
            }
            else
            {
                _suppressedStatusSource = null;
                _suppressedStatusMessage = string.Empty;
                ChromeStatusMessage = statusMessage;
                ChromeIsStatusError = statusIsError;
                _activeStatusSource = chrome;
                _activeStatusMessage = statusMessage;
                _chromeStatusTimer.Interval = statusIsError
                    ? TimeSpan.FromSeconds(9)
                    : TimeSpan.FromSeconds(4);
                _chromeStatusTimer.Stop();
                _chromeStatusTimer.Start();
            }
        }

        OnPropertyChanged(nameof(ChromeBackCommand));
        OnPropertyChanged(nameof(ChromePrimaryCommand));
        OnPropertyChanged(nameof(ChromeSecondaryCommand));
        OnPropertyChanged(nameof(ChromeTertiaryCommand));
    }

    private void RefreshLabels()
    {
        Title = _localization.Get("App.Title");
        Tagline = _localization.Get("App.Tagline");
        NavManage = _localization.Get("Nav.Manage");
        NavImport = _localization.Get("Nav.Import");
        NavPrint = _localization.Get("Nav.Print");
        NavHistory = _localization.Get("Nav.History");
        NavTypes = _localization.Get("Nav.Types");
        NavHelp = _localization.Get("Nav.Help");
        NavSettings = _localization.Get("Nav.Settings");
        NavSectionPrint = _localization.Get("Nav.Section.Print");
        NavSectionManage = _localization.Get("Nav.Section.Manage");
        NavSectionApp = _localization.Get("Nav.Section.App");
        Manage.RefreshLabels();
        Print.RefreshLabels();
        Settings.RefreshLabels();
        History.RefreshLabels();
        Types.RefreshLabels();
        Layout.RefreshLabels();
        Import.RefreshLabels();
        Help.RefreshLabels();
        RefreshChrome();
    }
}
