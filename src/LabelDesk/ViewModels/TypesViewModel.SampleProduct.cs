using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.ViewModels;

public partial class TypesViewModel
{
    [RelayCommand]
    private async Task ContinueToSampleProductAsync()
    {
        if (SelectedType is null)
            return;

        var id = string.IsNullOrWhiteSpace(EditId) ? NextTypeId() : EditId.Trim();
        if (IsNewType)
            id = EditId.Trim();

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
        if (result.IsFailure)
        {
            SetStatus(_localization.LocalizeMessage(result.Error), isError: true);
            return;
        }

        // Use the first existing product of this type as default values for the sample product editor.
        // If none exist yet (brand-new template) leave fields blank for the operator to fill in.
        var allProducts = await _products.GetAllAsync();
        var existingProduct = allProducts
            .FirstOrDefault(p => string.Equals(p.TypeId, SelectedType.Id, StringComparison.OrdinalIgnoreCase));

        var sampleProd = new Product
        {
            Barcode = existingProduct?.Barcode
                      ?? "590" + new Random().Next(100000000, 999999999).ToString(CultureInfo.InvariantCulture),
            Name = existingProduct?.Name ?? SelectedType.Name,
            TypeId = SelectedType.Id,
            Fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        };

        foreach (var field in SelectedType.Fields)
        {
            if (field.Role is LabelFieldRole.Product or LabelFieldRole.PrintVariable)
            {
                if (existingProduct is not null
                    && existingProduct.Fields.TryGetValue(field.Key, out var existingVal)
                    && !string.IsNullOrWhiteSpace(existingVal))
                {
                    sampleProd.Fields[field.Key] = existingVal;
                }
                else if (!string.IsNullOrWhiteSpace(field.DefaultValue))
                {
                    sampleProd.Fields[field.Key] = field.DefaultValue;
                }
                else
                {
                    sampleProd.Fields[field.Key] = string.Empty;
                }
            }
        }

        sampleProd.Fields["barcode"] = sampleProd.Barcode;
        sampleProd.Fields["name"] = sampleProd.Name;

        SampleProductEditor = new ProductEditorViewModel(SelectedType, sampleProd, isNew: true, _localization);
        ViewMode = TypesViewMode.SampleProduct;
    }

    [RelayCommand]
    private async Task ContinueToLayoutFromSampleProductAsync()
    {
        if (SelectedType is null)
            return;

        string? savedBarcode = null;
        if (SampleProductEditor is not null)
        {
            var prod = SampleProductEditor.ToProduct();
            if (!string.IsNullOrWhiteSpace(prod.Barcode))
            {
                var saveProd = await _products.SaveAsync(prod);
                if (saveProd.IsSuccess)
                    savedBarcode = prod.Barcode;
            }
        }

        var wasNew = IsNewType;
        _unsavedNewType = null;
        OnPropertyChanged(nameof(IsNewType));

        var typeId = SelectedType.Id;
        _suppressLayoutSync = true;
        try
        {
            ViewMode = TypesViewMode.Layout;
        }
        finally
        {
            _suppressLayoutSync = false;
        }

        if (wasNew)
        {
            await _layoutEditor.BeginNewTypeLayoutAsync(typeId);
        }
        else
        {
            await _layoutEditor.SelectTypeAsync(typeId, forceReload: true);
        }

        if (!string.IsNullOrWhiteSpace(savedBarcode))
        {
            await _layoutEditor.SelectPreviewProductAsync(savedBarcode);
        }

        OnPropertyChanged(nameof(ShowCreateLayoutTips));
    }

    [RelayCommand]
    private async Task SkipSampleProductAsync()
    {
        if (SelectedType is null)
            return;

        var wasNew = IsNewType;
        _unsavedNewType = null;
        OnPropertyChanged(nameof(IsNewType));

        var typeId = SelectedType.Id;
        _suppressLayoutSync = true;
        try
        {
            ViewMode = TypesViewMode.Layout;
        }
        finally
        {
            _suppressLayoutSync = false;
        }

        if (wasNew)
        {
            await _layoutEditor.BeginNewTypeLayoutAsync(typeId);
        }
        else
        {
            await _layoutEditor.SelectTypeAsync(typeId, forceReload: true);
        }

        OnPropertyChanged(nameof(ShowCreateLayoutTips));
    }

    [RelayCommand]
    private void BackToFieldsFromSample()
    {
        ViewMode = TypesViewMode.Fields;
    }
}
