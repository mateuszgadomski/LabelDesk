using CommunityToolkit.Mvvm.Input;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.ViewModels;

public partial class LayoutEditorViewModel
{
    [RelayCommand]
    private void OpenLabelSizeSettings() => _settingsViewModel.OpenPrinterLabelTab();

    [RelayCommand]
    private void AddRow()
    {
        var usedInLayout = new HashSet<string>(
            Rows.SelectMany(r => r.Columns).Select(c => c.FieldKey).Where(k => !string.IsNullOrWhiteSpace(k)),
            StringComparer.OrdinalIgnoreCase);

        var fieldKey = FieldKeys.FirstOrDefault(k => !k.Equals("barcode", StringComparison.OrdinalIgnoreCase) && !usedInLayout.Contains(k))
            ?? FieldKeys.FirstOrDefault(k => !usedInLayout.Contains(k))
            ?? FieldKeys.FirstOrDefault(k => k.Equals("name", StringComparison.OrdinalIgnoreCase))
            ?? FieldKeys.FirstOrDefault(k => !k.Equals("barcode", StringComparison.OrdinalIgnoreCase))
            ?? FieldKeys.FirstOrDefault()
            ?? "name";

        var row = new LayoutRow
        {
            HeightPercent = 10,
            AutoHeight = true,
            WidthPercent = 100,
            Alignment = LabelTextAlignment.Center,
            Justify = RowJustify.Fill,
            GapPercent = ColumnGapPercent,
            Columns =
            [
                new LayoutElement
                {
                    FieldKey = fieldKey,
                    Kind = ResolveKind(fieldKey),
                    FontSizePt = 14,
                    WidthPercent = 0,
                    Alignment = LabelTextAlignment.Center,
                    VerticalAlignment = LabelVerticalAlignment.Center,
                    ShowPrefix = false
                }
            ]
        };
        row.Normalize();
        Rows.Add(row);
        PackDraftRows();
        SelectedRow = row;
        SelectedElement = row.Columns[0];
        SelectionScope = LayoutSelectionScope.Row;
        MarkDirty();
    }

    [RelayCommand]
    private void DeleteRow()
    {
        if (SelectedRow is null)
            return;

        var confirm = _confirmation.Confirm(
            _localization.Get("Dialog.ConfirmDeleteTitle"),
            _localization.Get("Dialog.ConfirmDeleteRowMessage"),
            confirmButtonText: _localization.Get("Dialog.Delete"),
            isDanger: true);
        if (!confirm)
            return;

        var index = Rows.IndexOf(SelectedRow);
        Rows.Remove(SelectedRow);
        PackDraftRows();
        SelectedRow = Rows.Count == 0
            ? null
            : Rows[Math.Clamp(index, 0, Rows.Count - 1)];
        SelectedElement = SelectedRow?.Columns.FirstOrDefault();
        SelectionScope = SelectedRow is null ? LayoutSelectionScope.Layout : LayoutSelectionScope.Row;
        MarkDirty();
    }

    [RelayCommand]
    private void DeleteFieldFromRow()
    {
        if (SelectedRow is null || SelectedElement is null)
            return;

        var row = SelectedRow;
        var index = row.Columns.IndexOf(SelectedElement);
        if (index < 0)
            return;

        var confirm = _confirmation.Confirm(
            _localization.Get("Dialog.ConfirmDeleteTitle"),
            _localization.Get("Dialog.ConfirmDeleteFieldFromLayoutMessage"),
            confirmButtonText: _localization.Get("Dialog.Delete"),
            isDanger: true);
        if (!confirm)
            return;

        if (row.Columns.Count <= 1)
        {
            var rIndex = Rows.IndexOf(row);
            Rows.Remove(row);
            PackDraftRows();
            SelectedRow = Rows.Count == 0
                ? null
                : Rows[Math.Clamp(rIndex, 0, Rows.Count - 1)];
            SelectedElement = SelectedRow?.Columns.FirstOrDefault();
            SelectionScope = SelectedRow is null ? LayoutSelectionScope.Layout : LayoutSelectionScope.Row;
            MarkDirty();
            return;
        }

        row.Columns.RemoveAt(index);
        SelectedElement = row.Columns[Math.Clamp(index, 0, row.Columns.Count - 1)];
        SelectionScope = LayoutSelectionScope.Element;
        RebuildAddableFieldKeys();
        MarkDirty();
    }

    [RelayCommand]
    private void MoveRowUp()
    {
        if (SelectedRow is null)
            return;
        var index = Rows.IndexOf(SelectedRow);
        if (index <= 0)
            return;
        Rows.Move(index, index - 1);
        PackDraftRows();
        MarkDirty();
    }

    [RelayCommand]
    private void MoveRowDown()
    {
        if (SelectedRow is null)
            return;
        var index = Rows.IndexOf(SelectedRow);
        if (index < 0 || index >= Rows.Count - 1)
            return;
        Rows.Move(index, index + 1);
        PackDraftRows();
        MarkDirty();
    }

    [RelayCommand]
    private void MoveColumnLeft()
    {
        if (SelectedRow is null || SelectedElement is null)
            return;
        var index = SelectedRow.Columns.IndexOf(SelectedElement);
        if (index <= 0)
            return;
        SelectedRow.Columns.RemoveAt(index);
        SelectedRow.Columns.Insert(index - 1, SelectedElement);
        MarkDirty();
    }

    [RelayCommand]
    private void MoveColumnRight()
    {
        if (SelectedRow is null || SelectedElement is null)
            return;
        var index = SelectedRow.Columns.IndexOf(SelectedElement);
        if (index < 0 || index >= SelectedRow.Columns.Count - 1)
            return;
        SelectedRow.Columns.RemoveAt(index);
        SelectedRow.Columns.Insert(index + 1, SelectedElement);
        MarkDirty();
    }

    [RelayCommand]
    private void SetColumnCount(object? parameter)
    {
        if (SelectedRow is null)
            return;

        var count = parameter switch
        {
            int i => i,
            string s when int.TryParse(s, out var n) => n,
            _ => EditColumnCount
        };
        count = Math.Clamp(count, 1, LabelLayout.MaxColumns);
        var columns = SelectedRow.Columns;
        while (columns.Count < count)
        {
            var fieldKey = PickNextFieldKey(SelectedRow) ?? FieldKeys.FirstOrDefault() ?? "name";
            columns.Add(new LayoutElement
            {
                FieldKey = fieldKey,
                Kind = ResolveKind(fieldKey),
                FontSizePt = 14,
                WidthPercent = 0,
                Alignment = LabelTextAlignment.Center,
                VerticalAlignment = LabelVerticalAlignment.Center,
                ShowPrefix = false
            });
        }

        while (columns.Count > count)
            columns.RemoveAt(columns.Count - 1);

        SelectedRow.Normalize();
        if (SelectedElement is null || !columns.Contains(SelectedElement))
            SelectedElement = columns.FirstOrDefault();

        _suppressEditSync = true;
        EditColumnCount = columns.Count;
        _suppressEditSync = false;
        OnPropertyChanged(nameof(ShowSingleColumnFieldPicker));
        RebuildAddableFieldKeys();
        MarkDirty();
    }

    [RelayCommand]
    private void AddFieldToRow()
    {
        if (!CanAddField || SelectedRow is null)
            return;

        var key = PendingAddFieldKey;
        if (string.IsNullOrWhiteSpace(key)
            || !AddableFieldKeys.Contains(key, StringComparer.OrdinalIgnoreCase))
            key = AddableFieldKeys.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key))
            return;

        var element = new LayoutElement
        {
            FieldKey = key,
            Kind = ResolveKind(key),
            FontSizePt = 14,
            WidthPercent = 0,
            Alignment = LabelTextAlignment.Center,
            VerticalAlignment = LabelVerticalAlignment.Center,
            ShowPrefix = false
        };
        SelectedRow.Columns.Add(element);
        SelectedElement = element;
        SelectionScope = LayoutSelectionScope.Element;
        RebuildAddableFieldKeys();
        MarkDirty();
    }

    private void RebuildFieldKeys()
    {
        FieldKeys.Clear();
        if (SelectedType is null)
            return;

        foreach (var key in SelectedType.Fields
                     .OrderBy(f => f.SortOrder)
                     .ThenBy(f => f.Key, StringComparer.OrdinalIgnoreCase)
                     .Select(f => f.Key)
                     .Where(k => !string.IsNullOrWhiteSpace(k)))
        {
            FieldKeys.Add(key);
        }

        RebuildAddableFieldKeys();
    }

    private void RebuildAddableFieldKeys()
    {
        AddableFieldKeys.Clear();
        if (SelectedType is null)
        {
            PendingAddFieldKey = string.Empty;
            NotifyMoveChrome();
            return;
        }

        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (SelectedRow is not null)
        {
            foreach (var col in SelectedRow.Columns)
            {
                if (!string.IsNullOrWhiteSpace(col.FieldKey))
                    used.Add(col.FieldKey);
            }
        }

        foreach (var key in FieldKeys)
        {
            if (!used.Contains(key))
                AddableFieldKeys.Add(key);
        }

        if (string.IsNullOrWhiteSpace(PendingAddFieldKey)
            || !AddableFieldKeys.Contains(PendingAddFieldKey, StringComparer.OrdinalIgnoreCase))
            PendingAddFieldKey = AddableFieldKeys.FirstOrDefault() ?? string.Empty;

        NotifyMoveChrome();
    }

    private string? PickNextFieldKey(LayoutRow row)
    {
        var usedInRow = new HashSet<string>(
            row.Columns.Select(c => c.FieldKey).Where(k => !string.IsNullOrWhiteSpace(k)),
            StringComparer.OrdinalIgnoreCase);
        var usedInLayout = new HashSet<string>(
            Rows.SelectMany(r => r.Columns).Select(c => c.FieldKey).Where(k => !string.IsNullOrWhiteSpace(k)),
            StringComparer.OrdinalIgnoreCase);

        return FieldKeys.FirstOrDefault(k => !k.Equals("barcode", StringComparison.OrdinalIgnoreCase) && !usedInRow.Contains(k) && !usedInLayout.Contains(k))
            ?? FieldKeys.FirstOrDefault(k => !usedInRow.Contains(k) && !usedInLayout.Contains(k))
            ?? FieldKeys.FirstOrDefault(k => !k.Equals("barcode", StringComparison.OrdinalIgnoreCase) && !usedInRow.Contains(k))
            ?? FieldKeys.FirstOrDefault(k => !usedInRow.Contains(k));
    }

    private void ApplyKindFromField(LayoutElement element)
    {
        element.Kind = ResolveKind(element.FieldKey);
    }

    private LayoutElementKind ResolveKind(string fieldKey)
    {
        var field = SelectedType?.Fields.FirstOrDefault(f =>
            string.Equals(f.Key, fieldKey, StringComparison.OrdinalIgnoreCase));
        if (field?.DataType == FieldDataType.Barcode
            || string.Equals(fieldKey, "barcode", StringComparison.OrdinalIgnoreCase))
            return LayoutElementKind.Barcode;
        return LayoutElementKind.Text;
    }
}
