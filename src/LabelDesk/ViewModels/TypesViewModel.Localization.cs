using LabelDesk.Models;
using LabelDesk.Ui;

namespace LabelDesk.ViewModels;

public partial class TypesViewModel
{
    public void RefreshLabels()
    {
        PageTitle = _localization.Get("Types.Title");
        AddLabel = _localization.Get("Types.Add");
        DeleteLabel = _localization.Get("Types.Delete");
        SaveLabel = _localization.Get("Types.Save");
        FieldsLabel = _localization.Get("Types.Fields");
        BarcodeLabel = _localization.GetFieldLabel("barcode");
        NameLabel = _localization.GetFieldLabel("name");
        DetailsLabel = _localization.Get("Types.Details");
        AddFieldLabel = _localization.Get("Types.AddField");
        DeleteFieldLabel = _localization.Get("Types.DeleteField");
        FieldKeyLabel = _localization.Get("Types.FieldKey");
        FieldDisplayNameLabel = _localization.Get("Types.FieldDisplayName");
        FieldRoleLabel = _localization.Get("Types.FieldRole");
        FieldValueLabel = _localization.Get("Types.FieldValue");
        IdLabel = _localization.Get("Types.Id");
        BackLabel = _localization.Get("Types.Back");
        EditLabel = _localization.Get("Types.Edit");
        EditFieldsLabel = _localization.Get("Types.EditFields");
        BackToFieldsLabel = _localization.Get("Types.BackToFields");
        EditSelectedFieldLabel = _localization.Get("Types.EditSelectedField");
        EditLayoutLabel = _localization.Get("Types.EditLayout");
        MoveUpLabel = _localization.Get("Types.MoveUp");
        MoveDownLabel = _localization.Get("Types.MoveDown");
        TipsTitle = _localization.Get("Types.TipsTitle");
        TipRoles = _localization.Get("Types.TipRoles");
        TipOrder = _localization.Get("Types.TipOrder");
        TipLayout = _localization.Get("Types.TipLayout");
        TipSystem = _localization.Get("Types.TipSystem");
        TipConstants = _localization.Get("Types.TipConstants");
        NewTypeTipsTitle = _localization.Get("Types.NewTypeTipsTitle");
        NewTypeProgress = _localization.Get("Types.NewTypeProgress");
        NewTypeStepOne = _localization.Get("Types.NewTypeStepOne");
        NewTypeStepTwo = _localization.Get("Types.NewTypeStepTwo");
        NewTypeStepThree = _localization.Get("Types.NewTypeStepThree");
        NewTypeStepFour = _localization.Get("Types.NewTypeStepFour");
        SampleProductProgress = _localization.Get("Types.SampleProductProgress");
        SampleProductTipsTitle = _localization.Get("Types.SampleProductTipsTitle");
        SampleProductStepOne = _localization.Get("Types.SampleProductStepOne");
        SampleProductStepTwo = _localization.Get("Types.SampleProductStepTwo");
        SampleProductStepThree = _localization.Get("Types.SampleProductStepThree");
        SampleProductStepFour = _localization.Get("Types.SampleProductStepFour");
        SampleProductNotice = _localization.Get("Types.SampleProductNotice");
        SampleProductTitle = _localization.Get("Types.SampleProductTitle");
        ContinueToSampleProductLabel = _localization.Get("Types.ContinueToSampleProduct");
        ContinueToLayoutFromSampleLabel = _localization.Get("Types.ContinueToLayoutFromSample");
        SkipSampleProductLabel = _localization.Get("Types.SkipSampleProduct");
        CreateLayoutProgress = _localization.Get("Types.CreateLayoutProgress");
        CreateLayoutTipsTitle = _localization.Get("Types.CreateLayoutTipsTitle");
        CreateLayoutStepOne = _localization.Get("Types.CreateLayoutStepOne");
        CreateLayoutStepTwo = _localization.Get("Types.CreateLayoutStepTwo");
        CreateLayoutStepThree = _localization.Get("Types.CreateLayoutStepThree");
        CreateLayoutStepFour = _localization.Get("Types.CreateLayoutStepFour");
        LayoutReadyHint = _localization.Get("Types.LayoutReadyHint");
        ContinueToLayoutLabel = _localization.Get("Types.ContinueToLayout");
        CloneLabel = _localization.Get("Types.Clone");
        RolesGuideTitle = _localization.Get("Types.RolesGuideTitle");
        RoleProductTitle = _localization.Get("Types.RoleProductTitle");
        RoleProductDesc = _localization.Get("Types.RoleProductDesc");
        RoleConstantTitle = _localization.Get("Types.RoleConstantTitle");
        RoleConstantDesc = _localization.Get("Types.RoleConstantDesc");
        RoleVariableTitle = _localization.Get("Types.RoleVariableTitle");
        RoleVariableDesc = _localization.Get("Types.RoleVariableDesc");
        RoleDynamicTitle = _localization.Get("Types.RoleDynamicTitle");
        RoleDynamicDesc = _localization.Get("Types.RoleDynamicDesc");
        ConfigureDynamicRuleLabel = _localization.Get("Field.Dynamic.Configure");
        ConfigureDynamicRuleTooltip = _localization.Get("Field.Dynamic.ConfigureTooltip");
        SystemFieldsNotice = _localization.Get("Types.SystemFieldsNotice");
        SystemFieldBadgeLabel = _localization.Get("Types.SystemFieldBadge");
        MiniTipLabel = _localization.Get("Layout.MiniTipLabel");
        RebuildTipGuides();
        RebuildRoleOptions();
        _layoutEditor.RefreshLabels();
        if (SelectedType is not null && IsFieldsMode)
            LoadSelected();
    }

    private void RebuildTipGuides()
    {
        NewTypeGuideItems.Clear();
        NewTypeGuideItems.Add(new TipGuideItem(NewTypeStepOne, "1"));
        NewTypeGuideItems.Add(new TipGuideItem(NewTypeStepTwo, "2"));
        NewTypeGuideItems.Add(new TipGuideItem(NewTypeStepThree, "3"));
        NewTypeGuideItems.Add(new TipGuideItem(NewTypeStepFour, "4", emphasize: true));

        SampleProductGuideItems.Clear();
        SampleProductGuideItems.Add(new TipGuideItem(SampleProductStepOne, "1"));
        SampleProductGuideItems.Add(new TipGuideItem(SampleProductStepTwo, "2"));
        SampleProductGuideItems.Add(new TipGuideItem(SampleProductStepThree, "3"));
        SampleProductGuideItems.Add(new TipGuideItem(SampleProductStepFour, "4", emphasize: true));

        CreateLayoutGuideItems.Clear();
        CreateLayoutGuideItems.Add(new TipGuideItem(CreateLayoutStepOne, "1", showDivider: true));
        CreateLayoutGuideItems.Add(new TipGuideItem(CreateLayoutStepTwo, "2", showDivider: true));
        CreateLayoutGuideItems.Add(new TipGuideItem(CreateLayoutStepThree, "3", showDivider: true));
        CreateLayoutGuideItems.Add(new TipGuideItem(CreateLayoutStepFour, "4", emphasize: true, showDivider: false));

        RoleGuideItems.Clear();
        RoleGuideItems.Add(new TipGuideItem(RoleProductDesc, "1", title: RoleProductTitle, showDivider: true));
        RoleGuideItems.Add(new TipGuideItem(RoleConstantDesc, "2", title: RoleConstantTitle, showDivider: true));
        RoleGuideItems.Add(new TipGuideItem(RoleVariableDesc, "3", title: RoleVariableTitle, showDivider: true));
        RoleGuideItems.Add(new TipGuideItem(RoleDynamicDesc, "4", title: RoleDynamicTitle, showDivider: false));

        FieldGuideItems.Clear();
        FieldGuideItems.Add(new TipGuideItem(TipRoles));
        FieldGuideItems.Add(new TipGuideItem(TipOrder));
        FieldGuideItems.Add(new TipGuideItem(TipConstants));
        FieldGuideItems.Add(new TipGuideItem(TipSystem));
        FieldGuideItems.Add(new TipGuideItem(TipLayout));
    }

    private void RebuildRoleOptions()
    {
        var previous = RoleOptions.Select(o => o.Role).ToHashSet();
        RoleOptions.Clear();
        RoleOptions.Add(new RoleOption(LabelFieldRole.Product, _localization.Get("Field.Role.Product")));
        RoleOptions.Add(new RoleOption(LabelFieldRole.PrintVariable, _localization.Get("Field.Role.PrintVariable")));
        RoleOptions.Add(new RoleOption(LabelFieldRole.TypeConstant, _localization.Get("Field.Role.TypeConstant")));
        RoleOptions.Add(new RoleOption(LabelFieldRole.Dynamic, _localization.Get("Field.Role.Dynamic")));
        foreach (var field in Fields)
            field.RefreshRoleLabel(RoleOptions);
        _ = previous;
    }
}
