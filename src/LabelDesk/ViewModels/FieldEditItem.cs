using CommunityToolkit.Mvvm.ComponentModel;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.ViewModels;

public partial class FieldEditItem : ObservableObject
{
    [ObservableProperty] private string _key = string.Empty;
    [ObservableProperty] private string _displayName = string.Empty;
    [ObservableProperty] private LabelFieldRole _role = LabelFieldRole.Product;
    [ObservableProperty] private RoleOption? _selectedRole;
    [ObservableProperty] private string _constantValue = string.Empty;
    [ObservableProperty] private string _dynamicRuleSpec = string.Empty;
    [ObservableProperty] private string _dynamicRuleSummary = string.Empty;
    [ObservableProperty] private int _sortOrder;
    [ObservableProperty] private FieldDataType _dataType = FieldDataType.String;
    [ObservableProperty] private bool _required;

    public bool IsTypeConstant => Role == LabelFieldRole.TypeConstant;
    public bool IsDynamic => Role == LabelFieldRole.Dynamic;
    public bool IsSystemField => string.Equals(Key, "barcode", StringComparison.OrdinalIgnoreCase)
                                 || string.Equals(Key, "name", StringComparison.OrdinalIgnoreCase);
    public bool CanEditKey => !IsSystemField;
    public bool CanEditRole => true;
    public bool CanDelete => !IsSystemField;

    public static FieldEditItem FromField(
        LabelField field,
        string displayName,
        string constantValue,
        IEnumerable<RoleOption> roles,
        IDynamicFieldService? dynamicFields = null,
        ILocalizationService? localization = null)
    {
        var item = new FieldEditItem
        {
            Key = field.Key,
            DisplayName = displayName,
            Role = field.Role,
            DataType = field.DataType,
            Required = field.Required,
            SortOrder = field.SortOrder,
            ConstantValue = constantValue,
            DynamicRuleSpec = field.Role == LabelFieldRole.Dynamic ? (field.DefaultValue ?? constantValue) : string.Empty
        };
        item.SelectedRole = roles.FirstOrDefault(r => r.Role == field.Role) ?? roles.FirstOrDefault();
        if (dynamicFields != null && localization != null)
        {
            item.UpdateDynamicSummary(dynamicFields, localization);
        }
        return item;
    }

    public void UpdateDynamicSummary(IDynamicFieldService dynamicFields, ILocalizationService loc)
    {
        var rule = dynamicFields.ParseRule(DynamicRuleSpec);
        DynamicRuleSummary = dynamicFields.GetSummary(rule, loc);
    }

    public void RefreshRoleLabel(IEnumerable<RoleOption> roles) =>
        SelectedRole = roles.FirstOrDefault(r => r.Role == Role) ?? roles.FirstOrDefault();

    partial void OnSelectedRoleChanged(RoleOption? value)
    {
        if (value is null)
            return;
        Role = value.Role;
        OnPropertyChanged(nameof(IsTypeConstant));
        OnPropertyChanged(nameof(IsDynamic));
        if (Role == LabelFieldRole.Dynamic && string.IsNullOrWhiteSpace(DynamicRuleSpec))
        {
            DynamicRuleSpec = "{\"kind\":\"RandomText\",\"options\":[\"Miłego dnia!\",\"Świetnie dziś wyglądasz!\"]}";
        }
    }

    partial void OnRoleChanged(LabelFieldRole value)
    {
        OnPropertyChanged(nameof(IsTypeConstant));
        OnPropertyChanged(nameof(IsDynamic));
        if (value == LabelFieldRole.Dynamic && string.IsNullOrWhiteSpace(DynamicRuleSpec))
        {
            DynamicRuleSpec = "{\"kind\":\"RandomText\",\"options\":[\"Miłego dnia!\",\"Świetnie dziś wyglądasz!\"]}";
        }
    }

    public LabelField ToField(int sortOrder) => new()
    {
        Key = Key.Trim(),
        DisplayName = DisplayName.Trim(),
        Role = Role,
        DataType = DataType,
        Required = Required || IsSystem(),
        DefaultValue = Role == LabelFieldRole.TypeConstant ? ConstantValue : (Role == LabelFieldRole.Dynamic ? DynamicRuleSpec : null),
        SortOrder = sortOrder
    };

    private bool IsSystem() =>
        string.Equals(Key, "barcode", StringComparison.OrdinalIgnoreCase)
        || string.Equals(Key, "name", StringComparison.OrdinalIgnoreCase);
}
