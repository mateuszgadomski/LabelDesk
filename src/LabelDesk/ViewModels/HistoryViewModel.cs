using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.ViewModels;

public partial class HistoryViewModel : ObservableObject, IPageChrome
{
    private readonly IPrintHistoryRepository _history;
    private readonly ILocalizationService _localization;
    private readonly IConfirmationDialogService _confirmation;

    public HistoryViewModel(
        IPrintHistoryRepository history,
        ILocalizationService localization,
        IConfirmationDialogService? confirmation = null)
    {
        _history = history;
        _localization = localization;
        _confirmation = confirmation ?? new ConfirmationDialogService(localization);
        _localization.LanguageChanged += (_, _) =>
        {
            RefreshLabels();
            _ = RefreshAsync();
        };
        RefreshLabels();
    }

    public ObservableCollection<HistoryRow> Entries { get; } = [];
    public UiStatus Status { get; } = new();

    [ObservableProperty] private string _pageTitle = string.Empty;
    [ObservableProperty] private string _cleanupLabel = string.Empty;
    [ObservableProperty] private string _colWhen = string.Empty;
    [ObservableProperty] private string _colBarcode = string.Empty;
    [ObservableProperty] private string _colProduct = string.Empty;
    [ObservableProperty] private string _colQty = string.Empty;
    [ObservableProperty] private string _colStatus = string.Empty;
    [ObservableProperty] private string _colError = string.Empty;

    public string StatusMessage => Status.Message;
    public bool IsStatusError => Status.IsError;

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
    public bool ShowChromeSecondary => true;
    public string ChromeSecondaryLabel => CleanupLabel;
    public ICommand? ChromeSecondaryCommand => CleanupCommand;
    public bool ShowChromeTertiary => false;
    public string ChromeTertiaryLabel => string.Empty;
    public ICommand? ChromeTertiaryCommand => null;
    public string ChromeStatusMessage => StatusMessage;
    public bool ChromeIsStatusError => IsStatusError;

    public void RefreshLabels()
    {
        PageTitle = _localization.Get("History.Title");
        CleanupLabel = _localization.Get("History.Cleanup");
        ColWhen = _localization.Get("History.ColWhen");
        ColBarcode = _localization.GetFieldLabel("barcode");
        ColProduct = _localization.Get("History.ColProduct");
        ColQty = _localization.Get("History.ColQty");
        ColStatus = _localization.Get("History.ColStatus");
        ColError = _localization.Get("History.ColError");
    }

    public async Task RefreshAsync()
    {
        Entries.Clear();
        foreach (var entry in await _history.GetRecentAsync(60))
            Entries.Add(HistoryRow.From(entry, _localization));

        if (Entries.Count == 0)
            Status.InfoKey(_localization, "History.Empty");
        else
            Status.Clear();

        NotifyStatusBindings();
    }

    [RelayCommand]
    private async Task CleanupAsync()
    {
        var confirm = _confirmation.Confirm(
            _localization.Get("Dialog.ConfirmClearTitle"),
            _localization.Get("Dialog.ConfirmClearHistoryMessage"),
            confirmButtonText: _localization.Get("Dialog.Delete"),
            isDanger: true);
        if (!confirm)
            return;

        var deleted = await _history.ClearAllAsync();
        await RefreshAsync();
        Status.InfoKey(_localization, "History.Cleared", deleted);
        NotifyStatusBindings();
    }

    private void NotifyStatusBindings()
    {
        OnPropertyChanged(nameof(StatusMessage));
        OnPropertyChanged(nameof(IsStatusError));
    }
}

public sealed class HistoryRow
{
    public string PrintedAtLocal { get; init; } = string.Empty;
    public string Barcode { get; init; } = string.Empty;
    public string ProductName { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public string Status { get; init; } = string.Empty;
    public string ErrorMessage { get; init; } = string.Empty;

    public static HistoryRow From(PrintHistoryEntry entry, ILocalizationService localization)
    {
        var local = entry.PrintedAtUtc.ToLocalTime();
        return new HistoryRow
        {
            PrintedAtLocal = local.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.CurrentCulture),
            Barcode = entry.Barcode,
            ProductName = entry.ProductName,
            Quantity = entry.Quantity,
            Status = entry.Status.ToString(),
            ErrorMessage = string.IsNullOrWhiteSpace(entry.ErrorMessage)
                ? string.Empty
                : localization.LocalizeMessage(entry.ErrorMessage)
        };
    }
}
