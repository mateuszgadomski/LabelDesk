using Microsoft.Win32;

namespace LabelDesk.Services;

public interface IFileDialogService
{
    /// <summary>Returns the chosen path, or null if cancelled.</summary>
    string? PickSavePdf(string suggestedFileName);
    string? OpenFileDialog(string filter, string? defaultExt = null);
    string? SaveFileDialog(string suggestedFileName, string filter, string? defaultExt = null);
}

public sealed class FileDialogService : IFileDialogService
{
    public string? PickSavePdf(string suggestedFileName)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "PDF (*.pdf)|*.pdf",
            DefaultExt = ".pdf",
            AddExtension = true,
            FileName = suggestedFileName,
            OverwritePrompt = true
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? OpenFileDialog(string filter, string? defaultExt = null)
    {
        var dialog = new OpenFileDialog
        {
            Filter = filter,
            DefaultExt = defaultExt ?? string.Empty,
            CheckFileExists = true
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? SaveFileDialog(string suggestedFileName, string filter, string? defaultExt = null)
    {
        var dialog = new SaveFileDialog
        {
            Filter = filter,
            DefaultExt = defaultExt ?? string.Empty,
            AddExtension = true,
            FileName = suggestedFileName,
            OverwritePrompt = true
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
