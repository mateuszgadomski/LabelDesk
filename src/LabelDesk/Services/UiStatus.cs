using CommunityToolkit.Mvvm.ComponentModel;
using LabelDesk.Models;

namespace LabelDesk.Services;

/// <summary>
/// Shared operator status line: message + error styling flag.
/// Bind Message / IsError from the host ViewModel properties, or expose this object.
/// </summary>
public sealed partial class UiStatus : ObservableObject
{
    [ObservableProperty] private string _message = string.Empty;
    [ObservableProperty] private bool _isError;

    public void Clear()
    {
        IsError = false;
        Message = string.Empty;
    }

    public void Info(string message)
    {
        IsError = false;
        Message = message ?? string.Empty;
    }

    public void Error(string message)
    {
        IsError = true;
        Message = message ?? string.Empty;
    }

    public void InfoKey(ILocalizationService localization, string key, params object[] args) =>
        Info(args.Length == 0 ? localization.Get(key) : localization.Get(key, args));

    public void ErrorKey(ILocalizationService localization, string? keyOrMessage) =>
        Error(localization.LocalizeMessage(keyOrMessage));

    public void FromResult(ILocalizationService localization, Result result, string successKey = "Success.Saved")
    {
        if (result.IsSuccess)
            InfoKey(localization, successKey);
        else
            ErrorKey(localization, result.Error);
    }

    public void FromResult<T>(ILocalizationService localization, Result<T> result, string successKey = "Success.Saved")
    {
        if (result.IsSuccess)
            InfoKey(localization, successKey);
        else
            ErrorKey(localization, result.Error);
    }
}
