using System.Windows;

namespace LabelDesk.Views.Dialogs;

public partial class ConfirmationDialog : Window
{
    public string DialogTitle { get; set; }
    public string DialogMessage { get; set; }
    public string DangerNotice { get; set; }
    public bool HasDangerNotice => !string.IsNullOrWhiteSpace(DangerNotice);
    public string ConfirmText { get; set; }
    public string CancelText { get; set; }

    public ConfirmationDialog(
        string title,
        string message,
        string confirmText = "Zatwierdź",
        string cancelText = "Anuluj",
        bool isDanger = false,
        string dangerNotice = "")
    {
        DialogTitle = title;
        DialogMessage = message;
        ConfirmText = confirmText;
        CancelText = cancelText;
        DangerNotice = dangerNotice;

        InitializeComponent();

        if (isDanger)
        {
            if (TryFindResource("DangerButtonStyle") is Style dangerStyle)
            {
                ConfirmBtn.Style = dangerStyle;
            }
        }
    }

    public static bool ShowConfirmation(
        Window? owner,
        string title,
        string message,
        string confirmButtonText = "Zatwierdź",
        string cancelButtonText = "Anuluj",
        bool isDanger = false,
        string dangerNotice = "")
    {
        var dialog = new ConfirmationDialog(title, message, confirmButtonText, cancelButtonText, isDanger, dangerNotice);
        if (owner is not null)
            dialog.Owner = owner;
        else if (Application.Current?.MainWindow is not null)
            dialog.Owner = Application.Current.MainWindow;

        return dialog.ShowDialog() == true;
    }

    private void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }
}

