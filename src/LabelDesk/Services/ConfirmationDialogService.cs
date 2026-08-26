using System.Windows;
using LabelDesk.Views.Dialogs;

namespace LabelDesk.Services;

public interface IConfirmationDialogService
{
    bool Confirm(string title, string message, string confirmButtonText = "", string cancelButtonText = "", bool isDanger = false, string dangerNotice = "");
}

public class ConfirmationDialogService : IConfirmationDialogService
{
    private readonly ILocalizationService? _localization;

    public ConfirmationDialogService(ILocalizationService? localization = null)
    {
        _localization = localization;
    }

    public bool Confirm(string title, string message, string confirmButtonText = "", string cancelButtonText = "", bool isDanger = false, string dangerNotice = "")
    {
        if (Application.Current is null)
            return true;

        var owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
                    ?? Application.Current.MainWindow;

        var confirm = !string.IsNullOrWhiteSpace(confirmButtonText)
            ? confirmButtonText
            : (isDanger ? (_localization?.Get("Dialog.Delete") ?? "Usuń") : (_localization?.Get("Dialog.Confirm") ?? "Zatwierdź"));

        var cancel = !string.IsNullOrWhiteSpace(cancelButtonText)
            ? cancelButtonText
            : (_localization?.Get("Dialog.Cancel") ?? "Anuluj");

        return ConfirmationDialog.ShowConfirmation(
            owner,
            title,
            message,
            confirmButtonText: confirm,
            cancelButtonText: cancel,
            isDanger: isDanger,
            dangerNotice: dangerNotice);
    }
}

