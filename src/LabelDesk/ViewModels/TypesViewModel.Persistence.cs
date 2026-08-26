using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.ViewModels;

public partial class TypesViewModel
{
    [RelayCommand]
    private void AddType()
    {
        var id = NextTypeId();
        var type = new ProductType
        {
            Id = id,
            Name = _localization.Get("Types.NewTypeName"),
            Fields = DataBootstrapper.CreateSystemFields().Select(CloneField).ToList(),
            Constants = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase),
            LayoutFileName = "layout.json"
        };
        EnsureSortOrders(type.Fields);
        Types.Add(type);
        _unsavedNewType = type;
        SelectedType = type;
        ViewMode = TypesViewMode.Fields;
        OnPropertyChanged(nameof(IsNewType));
        OnPropertyChanged(nameof(ShowFieldTips));
    }

    [RelayCommand]
    private async Task CloneTypeAsync()
    {
        if (SelectedType is null || IsNewType)
            return;

        var source = SelectedType;
        var confirm = _confirmation.Confirm(
            _localization.Get("Dialog.ConfirmCloneTitle"),
            _localization.Get("Dialog.ConfirmCloneTypeMessage", source.Name),
            confirmButtonText: _localization.Get("Dialog.Clone"));
        if (!confirm)
            return;

        var id = NextTypeId();
        var copyName = $"{source.Name} {_localization.Get("Types.CopySuffix")}";
        var clone = new ProductType
        {
            Id = id,
            Name = copyName,
            Fields = source.Fields.Select(CloneField).ToList(),
            Constants = new Dictionary<string, string>(source.Constants, StringComparer.OrdinalIgnoreCase),
            LayoutFileName = "layout.json"
        };
        EnsureSortOrders(clone.Fields);

        var saveType = await _types.SaveAsync(clone);
        if (saveType.IsFailure)
        {
            SetStatus(_localization.LocalizeMessage(saveType.Error), isError: true);
            return;
        }

        var layout = await _types.GetLayoutAsync(source.Id) ?? DataBootstrapper.CreateTeaLayout();
        layout.Normalize();
        var saveLayout = await _types.SaveLayoutAsync(clone.Id, layout);
        if (saveLayout.IsFailure)
        {
            SetStatus(_localization.LocalizeMessage(saveLayout.Error), isError: true);
            return;
        }

        await RefreshAsync();
        SelectedType = Types.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase));
        SetStatus(_localization.Get("Success.Saved"));
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (SelectedType is null)
            return;

        if (IsNewType)
        {
            await ContinueToSampleProductAsync();
            return;
        }

        var id = string.IsNullOrWhiteSpace(EditId) ? NextTypeId() : EditId.Trim();

        SelectedType.Id = id;
        SelectedType.Name = string.IsNullOrWhiteSpace(EditName) ? id : EditName.Trim();
        EditId = SelectedType.Id;

        var fields = new List<LabelField>();
        var constants = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var order = 0;
        foreach (var item in Fields)
        {
            var key = item.Key.Trim();
            if (string.IsNullOrWhiteSpace(key))
                continue;
            var field = item.ToField(order++);
            fields.Add(field);
            if (field.Role == LabelFieldRole.TypeConstant)
                constants[field.Key] = item.ConstantValue ?? string.Empty;
            else if (field.Role == LabelFieldRole.Dynamic)
                constants[field.Key] = item.DynamicRuleSpec ?? string.Empty;
        }

        SelectedType.Fields = DataBootstrapper.DeduplicateFields(fields);
        SelectedType.Constants = constants;

        var result = await _types.SaveAsync(SelectedType);
        if (result.IsSuccess)
        {
            SetStatus(_localization.Get("Success.Saved"));
            await RefreshAsync();

            var typeId = SelectedType!.Id;
            LoadSelected();
            _suppressLayoutSync = true;
            try
            {
                ViewMode = TypesViewMode.Layout;
            }
            finally
            {
                _suppressLayoutSync = false;
            }

            await _layoutEditor.SelectTypeAsync(typeId, forceReload: true);
            OnPropertyChanged(nameof(ShowCreateLayoutTips));
        }
        else
        {
            SetStatus(_localization.LocalizeMessage(result.Error), isError: true);
        }
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        var type = SelectedType;
        if (type is null)
            return;

        var allProducts = await _products.GetAllAsync();
        var associatedProducts = allProducts.Where(p => string.Equals(p.TypeId, type.Id, StringComparison.OrdinalIgnoreCase)).ToList();

        var notice = associatedProducts.Count > 0
            ? _localization.Get("Dialog.ConfirmDeleteTypeWithProductsNotice", associatedProducts.Count)
            : _localization.Get("Dialog.ConfirmDeleteTypeNotice");

        var confirm = _confirmation.Confirm(
            _localization.Get("Dialog.ConfirmDeleteTitle"),
            _localization.Get("Dialog.ConfirmDeleteTypeMessage", type.Name),
            confirmButtonText: _localization.Get("Dialog.Delete"),
            isDanger: true,
            dangerNotice: notice);
        if (!confirm)
            return;

        foreach (var prod in associatedProducts)
        {
            await _products.DeleteAsync(prod.Barcode);
        }

        var result = await _types.DeleteAsync(type.Id);
        _unsavedNewType = null;
        SetStatus(
            result.IsSuccess ? _localization.Get("Success.Deleted") : _localization.LocalizeMessage(result.Error),
            isError: !result.IsSuccess);
        ViewMode = TypesViewMode.Overview;
        await RefreshAsync();
    }

    private string NextTypeId()
    {
        var max = 0;
        foreach (var type in Types)
        {
            if (int.TryParse(type.Id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) && n > max)
                max = n;
        }

        return (max + 1).ToString(CultureInfo.InvariantCulture);
    }
}
