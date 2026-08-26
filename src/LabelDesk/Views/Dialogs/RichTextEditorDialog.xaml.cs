using System.Windows;
using System.Windows.Controls;
using LabelDesk.Services;

namespace LabelDesk.Views.Dialogs;

public partial class RichTextEditorDialog : Window
{
    public string TitleText { get; set; }
    public string HeaderText { get; set; }
    public string PreviewLabelText { get; set; }
    public string HintText { get; set; }
    public string ApplyButtonText { get; set; }
    public string CancelButtonText { get; set; }
    public string BoldTooltip { get; set; }
    public string ItalicTooltip { get; set; }
    public string UnderlineTooltip { get; set; }
    public string NewLineTooltip { get; set; }

    public string ResultText { get; private set; } = string.Empty;

    public RichTextEditorDialog(string initialText, string? fieldName, ILocalizationService? localization)
    {
        var loc = localization;
        TitleText = loc?.Get("Dialog.RichEditorTitle") ?? "Edytor tekstu pola";
        HeaderText = string.IsNullOrWhiteSpace(fieldName)
            ? TitleText
            : $"{TitleText}: {fieldName}";
        PreviewLabelText = loc?.Get("Dialog.RichEditorPreview") ?? "Podgląd formatowania";
        HintText = loc?.Get("Dialog.RichEditorHint")
                   ?? "Krój i rozmiar czcionki oraz wyrównanie całego pola konfiguruje się w Edycji układu szablonu.";
        ApplyButtonText = loc?.Get("Dialog.RichEditorApply") ?? "Zastosuj";
        CancelButtonText = loc?.Get("Dialog.RichEditorCancel") ?? "Anuluj";
        BoldTooltip = loc?.Get("Dialog.RichEditorBold") ?? "Pogrubienie (**tekst**)";
        ItalicTooltip = loc?.Get("Dialog.RichEditorItalic") ?? "Kursywa (*tekst*)";
        UnderlineTooltip = loc?.Get("Dialog.RichEditorUnderline") ?? "Podkreślenie (__tekst__)";
        NewLineTooltip = loc?.Get("Dialog.RichEditorNewLine") ?? "Nowa linia (Enter)";

        InitializeComponent();

        InputBox.Text = initialText ?? string.Empty;
        UpdatePreview();
        Loaded += (_, _) =>
        {
            InputBox.Focus();
            InputBox.SelectionStart = InputBox.Text.Length;
        };
    }

    public static (bool Result, string FormattedText) ShowEditor(
        Window? owner,
        string initialText,
        string? fieldName = null,
        ILocalizationService? localization = null)
    {
        var dialog = new RichTextEditorDialog(initialText, fieldName, localization);
        if (owner is not null)
            dialog.Owner = owner;
        else if (Application.Current?.MainWindow is not null)
            dialog.Owner = Application.Current.MainWindow;

        var result = dialog.ShowDialog() == true;
        return (result, result ? dialog.ResultText : initialText);
    }

    private void OnInputTextChanged(object sender, TextChangedEventArgs e)
    {
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        if (PreviewBlock is null || InputBox is null)
            return;

        PreviewBlock.Inlines.Clear();
        FormattedTextHelper.PopulateInlines(PreviewBlock.Inlines, InputBox.Text);
    }

    private void OnBoldClick(object sender, RoutedEventArgs e)
    {
        WrapSelection("**", "**", "tekst");
    }

    private void OnItalicClick(object sender, RoutedEventArgs e)
    {
        WrapSelection("*", "*", "tekst");
    }

    private void OnUnderlineClick(object sender, RoutedEventArgs e)
    {
        WrapSelection("__", "__", "tekst");
    }

    private void OnNewLineClick(object sender, RoutedEventArgs e)
    {
        InsertText(Environment.NewLine);
    }

    private void WrapSelection(string prefix, string suffix, string placeholder)
    {
        var selection = InputBox.SelectedText;
        var start = InputBox.SelectionStart;
        var length = InputBox.SelectionLength;

        if (string.IsNullOrEmpty(selection))
        {
            var insert = $"{prefix}{placeholder}{suffix}";
            InputBox.SelectedText = insert;
            InputBox.SelectionStart = start + prefix.Length;
            InputBox.SelectionLength = placeholder.Length;
        }
        else
        {
            InputBox.SelectedText = $"{prefix}{selection}{suffix}";
            InputBox.SelectionStart = start;
            InputBox.SelectionLength = length + prefix.Length + suffix.Length;
        }
        InputBox.Focus();
    }

    private void InsertText(string insert)
    {
        var start = InputBox.SelectionStart;
        InputBox.SelectedText = insert;
        InputBox.SelectionStart = start + insert.Length;
        InputBox.SelectionLength = 0;
        InputBox.Focus();
    }

    private void OnApplyClick(object sender, RoutedEventArgs e)
    {
        ResultText = InputBox.Text;
        DialogResult = true;
        Close();
    }
}

