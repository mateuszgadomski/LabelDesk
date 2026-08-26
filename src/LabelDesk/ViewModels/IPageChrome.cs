using System.Windows.Input;

namespace LabelDesk.ViewModels;

/// <summary>
/// Shared page chrome for MainShell: title/description at top, Back + actions + status at bottom.
/// </summary>
public interface IPageChrome
{
    string ChromeTitle { get; }

    /// <summary>Optional subtitle under the title; empty hides it.</summary>
    string ChromeDescription { get; }

    bool ShowChromeBack { get; }
    string ChromeBackLabel { get; }
    ICommand? ChromeBackCommand { get; }

    bool ShowChromePrimary { get; }
    string ChromePrimaryLabel { get; }
    ICommand? ChromePrimaryCommand { get; }

    /// <summary>When false, primary action is dimmed (e.g. Save layout with no edits).</summary>
    bool ChromePrimaryEnabled { get; }

    /// <summary>Optional hint shown next to the primary button (e.g. unsaved layout tip).</summary>
    string ChromePrimaryHint { get; }

    bool ShowChromeSecondary { get; }
    string ChromeSecondaryLabel { get; }
    ICommand? ChromeSecondaryCommand { get; }

    /// <summary>Optional action left of secondary (e.g. Edit fields next to Download PDF).</summary>
    bool ShowChromeTertiary { get; }
    string ChromeTertiaryLabel { get; }
    ICommand? ChromeTertiaryCommand { get; }

    string ChromeStatusMessage { get; }
    bool ChromeIsStatusError { get; }
}
