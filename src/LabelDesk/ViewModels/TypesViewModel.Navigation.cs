using CommunityToolkit.Mvvm.Input;
using LabelDesk.Services;

namespace LabelDesk.ViewModels;

public partial class TypesViewModel
{
    public void OpenLayoutSection(string? typeId = null)
    {
        _layoutEditor.EndCreateSession();
        if (!string.IsNullOrWhiteSpace(typeId))
        {
            var match = Types.FirstOrDefault(t => string.Equals(t.Id, typeId, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
                SelectedType = match;
        }

        ViewMode = TypesViewMode.Layout;
        OnPropertyChanged(nameof(ShowCreateLayoutTips));
    }

    private async Task SyncLayoutEditorAsync(bool forceReload = false)
    {
        if (SelectedType is null)
            return;
        _layoutEditor.IsPreviewOnly = IsOverview;
        await _layoutEditor.SelectTypeAsync(SelectedType.Id, forceReload);
    }

    public async Task RefreshAsync()
    {
        try
        {
            var selectedId = SelectedType?.Id;
            var keepNew = _unsavedNewType;
            Types.Clear();
            foreach (var type in await _types.GetAllAsync())
                Types.Add(type);

            if (keepNew is not null && !Types.Any(t => string.Equals(t.Id, keepNew.Id, StringComparison.OrdinalIgnoreCase)))
            {
                Types.Add(keepNew);
                SelectedType = keepNew;
            }
            else
            {
                if (keepNew is not null && Types.Any(t => string.Equals(t.Id, keepNew.Id, StringComparison.OrdinalIgnoreCase)))
                    _unsavedNewType = null;
                SelectedType = Types.FirstOrDefault(t => t.Id == selectedId) ?? Types.FirstOrDefault();
            }

            OnPropertyChanged(nameof(IsNewType));
            OnPropertyChanged(nameof(ShowFieldTips));
            // SelectedType assignment above already kicks SyncLayoutEditorAsync when needed.
        }
        catch (Exception ex)
        {
            _log.Error("Failed to load types.", ex);
            SetStatus(_localization.Get("Error.Generic"), isError: true);
        }
    }

    private void LoadSelected()
    {
        Fields.Clear();
        SelectedField = null;
        if (SelectedType is null)
        {
            EditId = string.Empty;
            EditName = string.Empty;
            return;
        }

        SelectedType.Fields = DataBootstrapper.DeduplicateFields(SelectedType.Fields);
        EnsureSortOrders(SelectedType.Fields);

        EditId = SelectedType.Id;
        EditName = SelectedType.Name;

        foreach (var field in SelectedType.Fields.OrderBy(f => f.SortOrder).ThenBy(f => f.Key))
        {
            SelectedType.Constants.TryGetValue(field.Key, out var constantValue);
            var item = FieldEditItem.FromField(
                field,
                _localization.GetFieldLabel(field.Key, field.DisplayName),
                constantValue ?? field.DefaultValue ?? string.Empty,
                RoleOptions,
                _dynamicFields,
                _localization);
            Fields.Add(item);
        }

        SelectedField = Fields.FirstOrDefault();
    }

    private async void OnLayoutSaved(object? sender, string typeId)
    {
        ViewMode = TypesViewMode.Overview;
        SetStatus(_localization.Get("Success.Saved"));
        await RefreshAsync();
        SelectedType = Types.FirstOrDefault(t => string.Equals(t.Id, typeId, StringComparison.OrdinalIgnoreCase))
            ?? Types.FirstOrDefault();
        OnPropertyChanged(nameof(ShowCreateLayoutTips));
    }

    public void ResetToOverview()
    {
        if (_unsavedNewType is not null)
        {
            Types.Remove(_unsavedNewType);
            _unsavedNewType = null;
        }
        if (_layoutEditor.IsDirty)
            _ = _layoutEditor.DiscardDraftAsync();
        _layoutEditor.EndCreateSession();
        ViewMode = TypesViewMode.Overview;
        SetStatus(string.Empty);
        OnPropertyChanged(nameof(IsNewType));
        OnPropertyChanged(nameof(ShowFieldTips));
        OnPropertyChanged(nameof(ShowCreateLayoutTips));
    }

    [RelayCommand]
    private void BackToOverview()
    {
        if (_unsavedNewType is not null)
        {
            _ = _types.DeleteAsync(_unsavedNewType.Id);
            Types.Remove(_unsavedNewType);
            _unsavedNewType = null;
            OnPropertyChanged(nameof(IsNewType));
        }
        if (_layoutEditor.IsDirty)
            _ = _layoutEditor.DiscardDraftAsync();
        _layoutEditor.EndCreateSession();
        ViewMode = TypesViewMode.Overview;
        SetStatus(string.Empty);
        OnPropertyChanged(nameof(ShowCreateLayoutTips));
        _ = RefreshAsync();
    }

    [RelayCommand]
    private async Task OpenFieldsEditorAsync()
    {
        if (SelectedType is null)
            return;

        if (_layoutEditor.IsDirty)
            await _layoutEditor.SaveLayoutDirectAsync();

        ViewMode = TypesViewMode.Fields;
        LoadSelected();
    }

    [RelayCommand]
    private async Task OpenSelectedFieldEditorAsync()
    {
        if (SelectedType is null)
            return;

        if (_layoutEditor.IsDirty)
            await _layoutEditor.SaveLayoutDirectAsync();

        var selectedKey = _layoutEditor.SelectedElement?.FieldKey;
        ViewMode = TypesViewMode.Fields;
        LoadSelected();
        if (!string.IsNullOrWhiteSpace(selectedKey))
        {
            var match = Fields.FirstOrDefault(f =>
                string.Equals(f.Key, selectedKey, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
                SelectedField = match;
        }
    }

    [RelayCommand]
    private void OpenLayoutEditor()
    {
        if (SelectedType is null)
            return;
        _layoutEditor.EndCreateSession();
        ViewMode = TypesViewMode.Layout;
        OnPropertyChanged(nameof(ShowCreateLayoutTips));
    }
}
