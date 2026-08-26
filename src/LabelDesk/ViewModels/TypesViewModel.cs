using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using LabelDesk.Models;
using LabelDesk.Services;
using LabelDesk.Ui;

namespace LabelDesk.ViewModels;

public partial class TypesViewModel : ObservableObject, IPageChrome
{
    private readonly IProductTypeRepository _types;
    private readonly IProductRepository _products;
    private readonly ILocalizationService _localization;
    private readonly IAppLog _log;
    private readonly LayoutEditorViewModel _layoutEditor;
    private readonly IConfirmationDialogService _confirmation;
    private readonly IDynamicFieldService _dynamicFields;
    private ProductType? _unsavedNewType;
    private bool _suppressLayoutSync;

    public TypesViewModel(
        IProductTypeRepository types,
        IProductRepository products,
        ILocalizationService localization,
        IAppLog log,
        LayoutEditorViewModel layoutEditor,
        IConfirmationDialogService? confirmation = null,
        IDynamicFieldService? dynamicFields = null)
    {
        _types = types;
        _products = products;
        _localization = localization;
        _log = log;
        _layoutEditor = layoutEditor;
        _confirmation = confirmation ?? new ConfirmationDialogService(localization);
        _dynamicFields = dynamicFields ?? new DynamicFieldService();
        _layoutEditor.ShowTypePicker = false;
        _layoutEditor.IsPreviewOnly = true;
        _layoutEditor.ShowInlineSave = false;
        _layoutEditor.PropertyChanged += OnLayoutEditorChanged;
        _layoutEditor.LayoutSaved += OnLayoutSaved;
        _localization.LanguageChanged += (_, _) => RefreshLabels();
        RefreshLabels();
    }

    public LayoutEditorViewModel LayoutEditor => _layoutEditor;

    public ObservableCollection<ProductType> Types { get; } = [];
    public ObservableCollection<FieldEditItem> Fields { get; } = [];
    public ObservableCollection<RoleOption> RoleOptions { get; } = [];
    public ObservableCollection<TipGuideItem> NewTypeGuideItems { get; } = [];
    public ObservableCollection<TipGuideItem> SampleProductGuideItems { get; } = [];
    public ObservableCollection<TipGuideItem> FieldGuideItems { get; } = [];
    public ObservableCollection<TipGuideItem> CreateLayoutGuideItems { get; } = [];
    public ObservableCollection<TipGuideItem> RoleGuideItems { get; } = [];

    [ObservableProperty] private ProductType? _selectedType;
    [ObservableProperty] private TypesViewMode _viewMode = TypesViewMode.Overview;
    [ObservableProperty] private ProductEditorViewModel? _sampleProductEditor;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _isStatusError;
    [ObservableProperty] private string _editId = string.Empty;
    [ObservableProperty] private string _editName = string.Empty;
    [ObservableProperty] private string _pageTitle = string.Empty;
    [ObservableProperty] private string _addLabel = string.Empty;
    [ObservableProperty] private string _deleteLabel = string.Empty;
    [ObservableProperty] private string _saveLabel = string.Empty;
    [ObservableProperty] private string _fieldsLabel = string.Empty;
    [ObservableProperty] private string _nameLabel = string.Empty;
    [ObservableProperty] private string _detailsLabel = string.Empty;
    [ObservableProperty] private string _addFieldLabel = string.Empty;
    [ObservableProperty] private string _deleteFieldLabel = string.Empty;
    [ObservableProperty] private string _fieldKeyLabel = string.Empty;
    [ObservableProperty] private string _fieldDisplayNameLabel = string.Empty;
    [ObservableProperty] private string _fieldRoleLabel = string.Empty;
    [ObservableProperty] private string _fieldValueLabel = string.Empty;
    [ObservableProperty] private string _idLabel = string.Empty;
    [ObservableProperty] private string _backLabel = string.Empty;
    [ObservableProperty] private string _editLabel = string.Empty;
    [ObservableProperty] private string _editFieldsLabel = string.Empty;
    [ObservableProperty] private string _backToFieldsLabel = string.Empty;
    [ObservableProperty] private string _editSelectedFieldLabel = string.Empty;
    [ObservableProperty] private string _editLayoutLabel = string.Empty;
    [ObservableProperty] private string _moveUpLabel = string.Empty;
    [ObservableProperty] private string _moveDownLabel = string.Empty;
    [ObservableProperty] private string _tipsTitle = string.Empty;
    [ObservableProperty] private string _tipRoles = string.Empty;
    [ObservableProperty] private string _tipOrder = string.Empty;
    [ObservableProperty] private string _tipLayout = string.Empty;
    [ObservableProperty] private string _tipSystem = string.Empty;
    [ObservableProperty] private string _tipConstants = string.Empty;
    [ObservableProperty] private string _newTypeTipsTitle = string.Empty;
    [ObservableProperty] private string _newTypeProgress = string.Empty;
    [ObservableProperty] private string _newTypeStepOne = string.Empty;
    [ObservableProperty] private string _newTypeStepTwo = string.Empty;
    [ObservableProperty] private string _newTypeStepThree = string.Empty;
    [ObservableProperty] private string _newTypeStepFour = string.Empty;
    [ObservableProperty] private string _sampleProductProgress = string.Empty;
    [ObservableProperty] private string _sampleProductTipsTitle = string.Empty;
    [ObservableProperty] private string _sampleProductStepOne = string.Empty;
    [ObservableProperty] private string _sampleProductStepTwo = string.Empty;
    [ObservableProperty] private string _sampleProductStepThree = string.Empty;
    [ObservableProperty] private string _sampleProductStepFour = string.Empty;
    [ObservableProperty] private string _sampleProductNotice = string.Empty;
    [ObservableProperty] private string _sampleProductTitle = string.Empty;
    [ObservableProperty] private string _continueToSampleProductLabel = string.Empty;
    [ObservableProperty] private string _continueToLayoutFromSampleLabel = string.Empty;
    [ObservableProperty] private string _skipSampleProductLabel = string.Empty;
    [ObservableProperty] private string _createLayoutProgress = string.Empty;
    [ObservableProperty] private string _createLayoutTipsTitle = string.Empty;
    [ObservableProperty] private string _createLayoutStepOne = string.Empty;
    [ObservableProperty] private string _createLayoutStepTwo = string.Empty;
    [ObservableProperty] private string _createLayoutStepThree = string.Empty;
    [ObservableProperty] private string _createLayoutStepFour = string.Empty;
    [ObservableProperty] private string _layoutReadyHint = string.Empty;
    [ObservableProperty] private string _continueToLayoutLabel = string.Empty;
    [ObservableProperty] private string _cloneLabel = string.Empty;
    [ObservableProperty] private string _rolesGuideTitle = string.Empty;
    [ObservableProperty] private string _roleProductTitle = string.Empty;
    [ObservableProperty] private string _roleProductDesc = string.Empty;
    [ObservableProperty] private string _roleConstantTitle = string.Empty;
    [ObservableProperty] private string _roleConstantDesc = string.Empty;
    [ObservableProperty] private string _roleVariableTitle = string.Empty;
    [ObservableProperty] private string _roleVariableDesc = string.Empty;
    [ObservableProperty] private string _roleDynamicTitle = string.Empty;
    [ObservableProperty] private string _roleDynamicDesc = string.Empty;
    [ObservableProperty] private string _configureDynamicRuleLabel = string.Empty;
    [ObservableProperty] private string _configureDynamicRuleTooltip = string.Empty;
    [ObservableProperty] private string _systemFieldsNotice = string.Empty;
    [ObservableProperty] private string _systemFieldBadgeLabel = string.Empty;
    [ObservableProperty] private string _miniTipLabel = string.Empty;
    [ObservableProperty] private string _barcodeLabel = string.Empty;
    [ObservableProperty] private FieldEditItem? _selectedField;

    public bool IsOverview => ViewMode == TypesViewMode.Overview;
    public bool IsFieldsMode => ViewMode == TypesViewMode.Fields;
    public bool IsSampleProductMode => ViewMode == TypesViewMode.SampleProduct;
    public bool IsLayoutMode => ViewMode == TypesViewMode.Layout;
    public bool HasSelectedType => SelectedType is not null;
    public bool ShowTypeList => ViewMode == TypesViewMode.Overview;
    public bool IsNewType => _unsavedNewType is not null && ReferenceEquals(SelectedType, _unsavedNewType);
    public bool ShowFieldTips => IsFieldsMode;
    public bool ShowSampleProductTips => IsSampleProductMode;
    public bool ShowCreateLayoutTips => IsLayoutMode && _layoutEditor.IsCreateSession;
    public bool CanEditSelectedLayoutField =>
        IsLayoutMode && _layoutEditor.IsElementScope && _layoutEditor.HasSelectedElement;

    public string ChromeTitle => ViewMode switch
    {
        TypesViewMode.Fields => DetailsLabel,
        TypesViewMode.SampleProduct => SampleProductTitle,
        TypesViewMode.Layout => EditLayoutLabel,
        _ => PageTitle
    };

    public string ChromeDescription => SelectedType?.Name ?? string.Empty;

    public bool ShowChromeBack => ViewMode is TypesViewMode.Fields or TypesViewMode.SampleProduct or TypesViewMode.Layout;
    public string ChromeBackLabel => BackLabel;
    public ICommand? ChromeBackCommand => ViewMode switch
    {
        TypesViewMode.SampleProduct => BackToFieldsFromSampleCommand,
        _ => BackToOverviewCommand
    };

    public bool ShowChromePrimary => ViewMode is TypesViewMode.Fields or TypesViewMode.SampleProduct or TypesViewMode.Layout;
    public string ChromePrimaryLabel => ViewMode switch
    {
        TypesViewMode.Layout => _layoutEditor.SaveLabel,
        TypesViewMode.Fields when IsNewType => ContinueToSampleProductLabel,
        TypesViewMode.Fields => ContinueToLayoutLabel,
        TypesViewMode.SampleProduct => ContinueToLayoutFromSampleLabel,
        _ => SaveLabel
    };
    public ICommand? ChromePrimaryCommand => ViewMode switch
    {
        TypesViewMode.Layout => _layoutEditor.SaveCommand,
        TypesViewMode.Fields when IsNewType => ContinueToSampleProductCommand,
        TypesViewMode.SampleProduct => ContinueToLayoutFromSampleProductCommand,
        _ => SaveCommand
    };
    public bool ChromePrimaryEnabled =>
        ViewMode != TypesViewMode.Layout || _layoutEditor.IsDirty;
    public string ChromePrimaryHint =>
        ViewMode == TypesViewMode.Layout && _layoutEditor.IsDirty ? _layoutEditor.DirtyHint : string.Empty;

    public bool ShowChromeSecondary => ViewMode is TypesViewMode.Layout or TypesViewMode.SampleProduct;
    public string ChromeSecondaryLabel => ViewMode switch
    {
        TypesViewMode.SampleProduct => SkipSampleProductLabel,
        _ => _layoutEditor.ExportPdfLabel
    };
    public ICommand? ChromeSecondaryCommand => ViewMode switch
    {
        TypesViewMode.SampleProduct => SkipSampleProductCommand,
        _ => _layoutEditor.ExportPdfCommand
    };

    public bool ShowChromeTertiary => ViewMode == TypesViewMode.Layout;
    public string ChromeTertiaryLabel =>
        _layoutEditor.IsCreateSession ? BackToFieldsLabel : EditFieldsLabel;
    public ICommand? ChromeTertiaryCommand => OpenFieldsEditorCommand;

    public string ChromeStatusMessage =>
        ViewMode == TypesViewMode.Layout && !string.IsNullOrWhiteSpace(_layoutEditor.StatusMessage)
            ? _layoutEditor.StatusMessage
            : StatusMessage;

    public bool ChromeIsStatusError =>
        ViewMode == TypesViewMode.Layout && !string.IsNullOrWhiteSpace(_layoutEditor.StatusMessage)
            ? _layoutEditor.IsStatusError
            : IsStatusError;

    private void SetStatus(string message, bool isError = false)
    {
        IsStatusError = isError;
        StatusMessage = message;
    }

    partial void OnSelectedTypeChanged(ProductType? value)
    {
        OnPropertyChanged(nameof(HasSelectedType));
        OnPropertyChanged(nameof(IsNewType));
        OnPropertyChanged(nameof(ShowFieldTips));
        LoadSelected();
        if (IsOverview || IsLayoutMode)
            _ = SyncLayoutEditorAsync();
    }

    partial void OnViewModeChanged(TypesViewMode value)
    {
        OnPropertyChanged(nameof(IsOverview));
        OnPropertyChanged(nameof(IsFieldsMode));
        OnPropertyChanged(nameof(IsSampleProductMode));
        OnPropertyChanged(nameof(IsLayoutMode));
        OnPropertyChanged(nameof(ShowTypeList));
        OnPropertyChanged(nameof(ShowFieldTips));
        OnPropertyChanged(nameof(ShowSampleProductTips));
        OnPropertyChanged(nameof(ShowCreateLayoutTips));
        OnPropertyChanged(nameof(CanEditSelectedLayoutField));
        OnPropertyChanged(nameof(ChromeTitle));
        OnPropertyChanged(nameof(ChromeDescription));
        OnPropertyChanged(nameof(ShowChromeBack));
        OnPropertyChanged(nameof(ChromeBackLabel));
        OnPropertyChanged(nameof(ChromeBackCommand));
        OnPropertyChanged(nameof(ShowChromePrimary));
        OnPropertyChanged(nameof(ChromePrimaryLabel));
        OnPropertyChanged(nameof(ChromePrimaryCommand));
        OnPropertyChanged(nameof(ChromePrimaryEnabled));
        OnPropertyChanged(nameof(ChromePrimaryHint));
        OnPropertyChanged(nameof(ShowChromeSecondary));
        OnPropertyChanged(nameof(ChromeSecondaryLabel));
        OnPropertyChanged(nameof(ChromeSecondaryCommand));
        OnPropertyChanged(nameof(ShowChromeTertiary));
        OnPropertyChanged(nameof(ChromeTertiaryLabel));
        OnPropertyChanged(nameof(ChromeTertiaryCommand));

        _layoutEditor.IsPreviewOnly = value == TypesViewMode.Overview;
        if (!_suppressLayoutSync && value is TypesViewMode.Overview or TypesViewMode.Layout)
            _ = SyncLayoutEditorAsync();
        if (value == TypesViewMode.Fields)
            LoadSelected();
    }

    private void OnLayoutEditorChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LayoutEditorViewModel.SelectionScope)
            or nameof(LayoutEditorViewModel.SelectedElement)
            or nameof(LayoutEditorViewModel.SelectedRow)
            or nameof(LayoutEditorViewModel.Rows)
            or nameof(LayoutEditorViewModel.IsCreateSession)
            or null)
        {
            OnPropertyChanged(nameof(CanEditSelectedLayoutField));
            OnPropertyChanged(nameof(ShowCreateLayoutTips));
        }
    }
}
