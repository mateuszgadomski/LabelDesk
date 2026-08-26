using CommunityToolkit.Mvvm.Input;
using LabelDesk.Models;

namespace LabelDesk.ViewModels;

public partial class TypesViewModel
{
    [RelayCommand]
    private void AddField()
    {
        var order = Fields.Count == 0 ? 0 : Fields.Max(f => f.SortOrder) + 1;
        var field = new LabelField
        {
            Key = $"field{order + 1}",
            DisplayName = _localization.Get("Types.NewFieldName"),
            Role = LabelFieldRole.Product,
            DataType = FieldDataType.String,
            SortOrder = order
        };
        var item = FieldEditItem.FromField(field, field.DisplayName, string.Empty, RoleOptions);
        Fields.Add(item);
        SelectedField = item;
    }

    [RelayCommand]
    private void DeleteField(FieldEditItem? item)
    {
        item ??= SelectedField;
        if (item is null)
            return;
        if (IsSystemField(item.Key))
        {
            SetStatus(_localization.Get("Types.CannotDeleteSystemField"), isError: true);
            return;
        }

        var confirm = _confirmation.Confirm(
            _localization.Get("Dialog.ConfirmDeleteTitle"),
            _localization.Get("Dialog.ConfirmDeleteFieldMessage", item.DisplayName),
            confirmButtonText: _localization.Get("Dialog.Delete"),
            isDanger: true);
        if (!confirm)
            return;

        Fields.Remove(item);
        RebuildFieldsCollection();
        SelectedField = Fields.FirstOrDefault();
        SetStatus(string.Empty);
    }

    [RelayCommand]
    private void MoveFieldUp(FieldEditItem? item)
    {
        item ??= SelectedField;
        if (item is null)
            return;
        var index = Fields.IndexOf(item);
        if (index <= 0)
            return;
        Fields.Move(index, index - 1);
        RebuildFieldsCollection();
        SelectedField = Fields.ElementAtOrDefault(index - 1);
    }

    [RelayCommand]
    private void MoveFieldDown(FieldEditItem? item)
    {
        item ??= SelectedField;
        if (item is null)
            return;
        var index = Fields.IndexOf(item);
        if (index < 0 || index >= Fields.Count - 1)
            return;
        Fields.Move(index, index + 1);
        RebuildFieldsCollection();
        SelectedField = Fields.ElementAtOrDefault(index + 1);
    }

    [RelayCommand]
    private void EditDynamicRule(FieldEditItem? item)
    {
        if (item is null) return;
        var dialog = new Views.Dialogs.DynamicFieldEditorDialog(
            string.IsNullOrWhiteSpace(item.DisplayName) ? item.Key : item.DisplayName,
            item.DynamicRuleSpec,
            _dynamicFields,
            _localization)
        {
            Owner = System.Windows.Application.Current?.MainWindow
        };

        if (dialog.ShowDialog() == true)
        {
            item.DynamicRuleSpec = dialog.RuleSpec;
            item.UpdateDynamicSummary(_dynamicFields, _localization);
        }
    }

    private void RebuildFieldsCollection()
    {
        ReindexSortOrders();
        var ordered = Fields.ToList();
        var selectedKey = SelectedField?.Key;
        Fields.Clear();
        foreach (var item in ordered)
            Fields.Add(item);
        SelectedField = Fields.FirstOrDefault(f =>
            string.Equals(f.Key, selectedKey, StringComparison.OrdinalIgnoreCase)) ?? Fields.FirstOrDefault();
    }

    private void ReindexSortOrders()
    {
        for (var i = 0; i < Fields.Count; i++)
            Fields[i].SortOrder = i;
    }

    private static void EnsureSortOrders(List<LabelField> fields)
    {
        if (fields.All(f => f.SortOrder == 0) && fields.Count > 1)
        {
            for (var i = 0; i < fields.Count; i++)
                fields[i].SortOrder = i;
        }
    }

    private static bool IsSystemField(string key) =>
        string.Equals(key, "barcode", StringComparison.OrdinalIgnoreCase)
        || string.Equals(key, "name", StringComparison.OrdinalIgnoreCase);

    private static LabelField CloneField(LabelField field) => new()
    {
        Key = field.Key,
        DisplayName = field.DisplayName,
        Role = field.Role,
        DataType = field.DataType,
        Required = field.Required,
        DefaultValue = field.DefaultValue,
        SortOrder = field.SortOrder
    };
}
