using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LabelDesk.Views.Dialogs;

namespace LabelDesk.Controls;

public partial class FormattedFieldEditor : UserControl
{
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            nameof(Text),
            typeof(string),
            typeof(FormattedFieldEditor),
            new FrameworkPropertyMetadata(
                string.Empty,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnTextPropertyChanged));

    public static readonly DependencyProperty FieldNameProperty =
        DependencyProperty.Register(
            nameof(FieldName),
            typeof(string),
            typeof(FormattedFieldEditor),
            new PropertyMetadata(string.Empty));

    public FormattedFieldEditor()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateDisplay();
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string FieldName
    {
        get => (string)GetValue(FieldNameProperty);
        set => SetValue(FieldNameProperty, value);
    }

    private static void OnTextPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FormattedFieldEditor editor)
            editor.UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        if (ContentDisplay is null)
            return;

        if (string.IsNullOrWhiteSpace(Text))
        {
            ContentDisplay.Text = "(Brak zawartości - kliknij, aby sformatować)";
            ContentDisplay.SetResourceReference(TextBlock.ForegroundProperty, "SecondaryText");
            ContentDisplay.FontStyle = FontStyles.Italic;
        }
        else
        {
            var singleLine = Text.Replace("\r\n", " ").Replace("\n", " ").Replace("\r", " ").Trim();
            ContentDisplay.Text = singleLine;
            ContentDisplay.SetResourceReference(TextBlock.ForegroundProperty, "PrimaryText");
            ContentDisplay.FontStyle = FontStyles.Normal;
        }
    }

    private void OnCardClick(object sender, MouseButtonEventArgs e)
    {
        OpenEditorDialog();
    }

    private void OnCardKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Space)
        {
            OpenEditorDialog();
            e.Handled = true;
        }
    }

    private void OpenEditorDialog()
    {
        var owner = Window.GetWindow(this);
        var (applied, formattedText) = RichTextEditorDialog.ShowEditor(owner, Text, FieldName);
        if (applied)
        {
            Text = formattedText;
            UpdateDisplay();
        }
    }
}
