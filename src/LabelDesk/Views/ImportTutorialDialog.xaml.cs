using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using LabelDesk.Services;

namespace LabelDesk.Views;

public sealed class TutorialScenarioItem
{
    public int Index { get; init; }
    public string Title { get; init; } = string.Empty;
    public string ShortTag { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string FileContextText { get; init; } = string.Empty;
    public string SampleFileInput { get; init; } = string.Empty;
    public string ConfigTargetField { get; init; } = string.Empty;
    public string ConfigSourceColumn { get; init; } = string.Empty;
    public string ConfigRuleName { get; init; } = string.Empty;
    public string ConfigRuleParam { get; init; } = string.Empty;
    public string ResultOutput { get; init; } = string.Empty;
    public string ExplanationText { get; init; } = string.Empty;
}

public partial class ImportTutorialDialog : Window, INotifyPropertyChanged
{
    private readonly ILocalizationService _localization;

    public ObservableCollection<TutorialScenarioItem> Scenarios { get; } = [];

    private TutorialScenarioItem? _selectedScenario;
    public TutorialScenarioItem? SelectedScenario
    {
        get => _selectedScenario;
        set
        {
            if (_selectedScenario != value)
            {
                _selectedScenario = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedScenario)));
            }
        }
    }

    public string HeaderText { get; private set; } = string.Empty;
    public string SubtitleText { get; private set; } = string.Empty;
    public string PickScenarioText { get; private set; } = string.Empty;
    public string Section1Text { get; private set; } = string.Empty;
    public string Section2Text { get; private set; } = string.Empty;
    public string Section3Text { get; private set; } = string.Empty;
    public string FieldLabelText { get; private set; } = string.Empty;
    public string ColumnLabelText { get; private set; } = string.Empty;
    public string RuleLabelText { get; private set; } = string.Empty;
    public string ParamLabelText { get; private set; } = string.Empty;
    public string FooterTipText { get; private set; } = string.Empty;
    public string CloseButtonText { get; private set; } = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    public ImportTutorialDialog(ILocalizationService localization)
    {
        _localization = localization;
        InitializeComponent();
        DataContext = this;
        LoadLabels();
        LoadScenarios();
        if (Scenarios.Count > 0)
            SelectedScenario = Scenarios[0];
    }

    private void LoadLabels()
    {
        Title = _localization.Get("Import.Tutorial.WindowTitle");
        HeaderText = _localization.Get("Import.Tutorial.Header");
        SubtitleText = _localization.Get("Import.Tutorial.Subtitle");
        PickScenarioText = _localization.Get("Import.Tutorial.PickScenario");
        Section1Text = _localization.Get("Import.Tutorial.Section1");
        Section2Text = _localization.Get("Import.Tutorial.Section2");
        Section3Text = _localization.Get("Import.Tutorial.Section3");
        FieldLabelText = _localization.Get("Import.Tutorial.FieldLabel");
        ColumnLabelText = _localization.Get("Import.Tutorial.ColumnLabel");
        RuleLabelText = _localization.Get("Import.Tutorial.RuleLabel");
        ParamLabelText = _localization.Get("Import.Tutorial.ParamLabel");
        FooterTipText = _localization.Get("Import.Tutorial.FooterTip");
        CloseButtonText = _localization.Get("Import.Tutorial.Close");
    }

    private void LoadScenarios()
    {
        for (var i = 1; i <= 5; i++)
        {
            var prefix = $"Import.Tutorial.S{i}.";
            Scenarios.Add(new TutorialScenarioItem
            {
                Index = i,
                Title = _localization.Get(prefix + "Title"),
                ShortTag = _localization.Get(prefix + "ShortTag"),
                Description = _localization.Get(prefix + "Description"),
                FileContextText = _localization.Get(prefix + "FileContext"),
                SampleFileInput = _localization.Get(prefix + "SampleInput"),
                ConfigTargetField = _localization.Get(prefix + "ConfigTarget"),
                ConfigSourceColumn = _localization.Get(prefix + "ConfigSource"),
                ConfigRuleName = _localization.Get(prefix + "ConfigRule"),
                ConfigRuleParam = _localization.Get(prefix + "ConfigParam"),
                ResultOutput = _localization.Get(prefix + "Result"),
                ExplanationText = _localization.Get(prefix + "Explanation")
            });
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
