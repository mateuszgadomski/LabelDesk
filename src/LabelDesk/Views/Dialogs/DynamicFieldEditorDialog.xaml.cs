using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.Views.Dialogs;

public partial class DynamicFieldEditorDialog : Window, INotifyPropertyChanged
{
    private readonly IDynamicFieldService _dynamicFields;
    private readonly ILocalizationService _localization;
    private DynamicRuleKind _kind = DynamicRuleKind.RandomText;
    private string _randomTextOptions = string.Empty;
    private string _dateFormat = "dd.MM.yyyy";
    private int _offsetAmount = 30;
    private DateOffsetUnit _selectedOffsetUnit = DateOffsetUnit.Days;
    private int _minMonthOffset = 1;
    private int _maxMonthOffset = 4;
    private int _minDay = 1;
    private int _maxDay = 28;
    private string _pattern = "{today:dd.MM.yyyy}";
    private string _previewValue = string.Empty;

    public DynamicFieldEditorDialog(
        string fieldName,
        string? initialRuleSpec,
        IDynamicFieldService dynamicFields,
        ILocalizationService localization)
    {
        _dynamicFields = dynamicFields;
        _localization = localization;

        InitializeComponent();
        DataContext = this;

        TitleText = _localization.Get("Dialog.DynamicEditorTitle", fieldName);
        HeaderText = TitleText;
        CancelButtonText = _localization.Get("Dialog.DynamicCancel");
        SaveButtonText = _localization.Get("Dialog.DynamicSave");
        KindRandomTextLabel = _localization.Get("Dialog.DynamicKindRandomText");
        KindCurrentDateLabel = _localization.Get("Dialog.DynamicKindCurrentDate");
        KindOffsetDateLabel = _localization.Get("Dialog.DynamicKindOffsetDate");
        KindRandomDateRangeLabel = _localization.Get("Dialog.DynamicKindRandomDateRange");
        KindCustomPatternLabel = _localization.Get("Dialog.DynamicKindCustomPattern");
        RandomTextHint = _localization.Get("Dialog.DynamicRandomTextHint");
        DateFormatLabel = _localization.Get("Dialog.DynamicDateFormatLabel");
        OffsetAmountLabel = _localization.Get("Dialog.DynamicOffsetAmountLabel");
        OffsetUnitLabel = _localization.Get("Dialog.DynamicOffsetUnitLabel");
        MinMonthOffsetLabel = _localization.Get("Dialog.DynamicMinMonthOffsetLabel");
        MaxMonthOffsetLabel = _localization.Get("Dialog.DynamicMaxMonthOffsetLabel");
        MinDayLabel = _localization.Get("Dialog.DynamicMinDayLabel");
        MaxDayLabel = _localization.Get("Dialog.DynamicMaxDayLabel");
        PatternHint = _localization.Get("Dialog.DynamicPatternHint");
        PreviewTitle = _localization.Get("Dialog.DynamicPreviewTitle");
        RerollButtonText = _localization.Get("Dialog.DynamicReroll");

        SupportedDateFormats = _dynamicFields.GetSupportedDateFormats();
        OffsetUnits = [DateOffsetUnit.Days, DateOffsetUnit.Months, DateOffsetUnit.Years];

        LoadFromSpec(initialRuleSpec);
        UpdatePreview();
    }

    public string TitleText { get; }
    public string HeaderText { get; }
    public string CancelButtonText { get; }
    public string SaveButtonText { get; }
    public string KindRandomTextLabel { get; }
    public string KindCurrentDateLabel { get; }
    public string KindOffsetDateLabel { get; }
    public string KindRandomDateRangeLabel { get; }
    public string KindCustomPatternLabel { get; }
    public string RandomTextHint { get; }
    public string DateFormatLabel { get; }
    public string OffsetAmountLabel { get; }
    public string OffsetUnitLabel { get; }
    public string MinMonthOffsetLabel { get; }
    public string MaxMonthOffsetLabel { get; }
    public string MinDayLabel { get; }
    public string MaxDayLabel { get; }
    public string PatternHint { get; }
    public string PreviewTitle { get; }
    public string RerollButtonText { get; }

    public IReadOnlyList<string> SupportedDateFormats { get; }
    public IReadOnlyList<DateOffsetUnit> OffsetUnits { get; }

    public string RuleSpec { get; private set; } = string.Empty;

    public DynamicRuleKind Kind
    {
        get => _kind;
        set
        {
            if (_kind == value) return;
            _kind = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsRandomTextKind));
            OnPropertyChanged(nameof(IsCurrentDateKind));
            OnPropertyChanged(nameof(IsOffsetDateKind));
            OnPropertyChanged(nameof(IsRandomDateRangeKind));
            OnPropertyChanged(nameof(IsCustomPatternKind));
            OnPropertyChanged(nameof(CanReroll));
            UpdatePreview();
        }
    }

    public bool CanReroll => IsRandomTextKind || IsRandomDateRangeKind || IsCustomPatternKind;

    public bool IsRandomTextKind
    {
        get => Kind == DynamicRuleKind.RandomText;
        set { if (value) Kind = DynamicRuleKind.RandomText; }
    }

    public bool IsCurrentDateKind
    {
        get => Kind == DynamicRuleKind.CurrentDate;
        set { if (value) Kind = DynamicRuleKind.CurrentDate; }
    }

    public bool IsOffsetDateKind
    {
        get => Kind == DynamicRuleKind.OffsetDate;
        set { if (value) Kind = DynamicRuleKind.OffsetDate; }
    }

    public bool IsRandomDateRangeKind
    {
        get => Kind == DynamicRuleKind.RandomDateRange;
        set { if (value) Kind = DynamicRuleKind.RandomDateRange; }
    }

    public bool IsCustomPatternKind
    {
        get => Kind == DynamicRuleKind.CustomPattern;
        set { if (value) Kind = DynamicRuleKind.CustomPattern; }
    }

    public string RandomTextOptions
    {
        get => _randomTextOptions;
        set { if (_randomTextOptions != value) { _randomTextOptions = value; OnPropertyChanged(); UpdatePreview(); } }
    }

    public string DateFormat
    {
        get => _dateFormat;
        set { if (_dateFormat != value) { _dateFormat = value; OnPropertyChanged(); UpdatePreview(); } }
    }

    public int OffsetAmount
    {
        get => _offsetAmount;
        set { if (_offsetAmount != value) { _offsetAmount = value; OnPropertyChanged(); UpdatePreview(); } }
    }

    public DateOffsetUnit SelectedOffsetUnit
    {
        get => _selectedOffsetUnit;
        set { if (_selectedOffsetUnit != value) { _selectedOffsetUnit = value; OnPropertyChanged(); UpdatePreview(); } }
    }

    public int MinMonthOffset
    {
        get => _minMonthOffset;
        set { if (_minMonthOffset != value) { _minMonthOffset = value; OnPropertyChanged(); UpdatePreview(); } }
    }

    public int MaxMonthOffset
    {
        get => _maxMonthOffset;
        set { if (_maxMonthOffset != value) { _maxMonthOffset = value; OnPropertyChanged(); UpdatePreview(); } }
    }

    public int MinDay
    {
        get => _minDay;
        set { if (_minDay != value) { _minDay = value; OnPropertyChanged(); UpdatePreview(); } }
    }

    public int MaxDay
    {
        get => _maxDay;
        set { if (_maxDay != value) { _maxDay = value; OnPropertyChanged(); UpdatePreview(); } }
    }

    public string Pattern
    {
        get => _pattern;
        set { if (_pattern != value) { _pattern = value; OnPropertyChanged(); UpdatePreview(); } }
    }

    public string PreviewValue
    {
        get => _previewValue;
        private set { if (_previewValue != value) { _previewValue = value; OnPropertyChanged(); } }
    }

    private void LoadFromSpec(string? spec)
    {
        var rule = _dynamicFields.ParseRule(spec);
        _kind = rule.Kind;
        _randomTextOptions = string.Join(Environment.NewLine, rule.Options);
        if (string.IsNullOrWhiteSpace(_randomTextOptions) && rule.Kind == DynamicRuleKind.RandomText)
        {
            _randomTextOptions = "Miłego dnia!" + Environment.NewLine + "Świetnie dziś wyglądasz!" + Environment.NewLine + "Dziękujemy za zakupy!";
        }

        _dateFormat = string.IsNullOrWhiteSpace(rule.DateFormat) ? "dd.MM.yyyy" : rule.DateFormat;
        _offsetAmount = rule.OffsetAmount;
        _selectedOffsetUnit = rule.OffsetUnit;
        _minMonthOffset = rule.MinMonthOffset;
        _maxMonthOffset = rule.MaxMonthOffset;
        _minDay = rule.MinDay;
        _maxDay = rule.MaxDay;
        _pattern = string.IsNullOrWhiteSpace(rule.Pattern) ? "Ważne do: {date:+180d:dd.MM.yyyy}" : rule.Pattern;
    }

    public DynamicRule BuildRule()
    {
        var options = _randomTextOptions
            .Split([Environment.NewLine, "\n", "\r"], StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => !string.IsNullOrEmpty(s))
            .ToList();

        return new DynamicRule
        {
            Kind = Kind,
            Options = options,
            DateFormat = string.IsNullOrWhiteSpace(DateFormat) ? "dd.MM.yyyy" : DateFormat.Trim(),
            OffsetAmount = OffsetAmount,
            OffsetUnit = SelectedOffsetUnit,
            MinMonthOffset = MinMonthOffset,
            MaxMonthOffset = MaxMonthOffset,
            MinDay = MinDay,
            MaxDay = MaxDay,
            Pattern = Pattern?.Trim() ?? string.Empty
        };
    }

    private void UpdatePreview()
    {
        var rule = BuildRule();
        PreviewValue = _dynamicFields.GeneratePreview(rule);
    }

    private void OnRerollClick(object sender, RoutedEventArgs e)
    {
        UpdatePreview();
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        var rule = BuildRule();
        RuleSpec = _dynamicFields.FormatRule(rule);
        DialogResult = true;
        Close();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

