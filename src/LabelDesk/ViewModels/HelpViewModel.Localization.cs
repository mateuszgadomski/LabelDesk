namespace LabelDesk.ViewModels;

public partial class HelpViewModel
{
    public void RefreshLabels()
    {
        PageTitle = _localization.Get("Help.Title");
        GuideTabLabel = _localization.Get("Help.Guide");
        WhatsNewTabLabel = _localization.Get("Help.WhatsNew");
        ChangelogTabLabel = _localization.Get("Help.Changelog");
        SecurityTabLabel = _localization.Get("Help.Security");
        LicenseTabLabel = _localization.Get("Help.License");
        SearchPlaceholder = _localization.Get("Help.SearchPlaceholder");
        StepsTitle = _localization.Get("Help.StepsTitle");
        ShortcutsTitle = _localization.Get("Help.ShortcutsTitle");
        TipsTitle = _localization.Get("Help.TipsTitle");
        FeaturesTitle = _localization.Get("Help.FeaturesTitle");
        HowToUseTitle = _localization.Get("Help.HowToUseTitle");
        OperatorTipsTitle = _localization.Get("Help.OperatorTipsTitle");
        UpdateSearchResultsText();
    }

    private void UpdateSearchResultsText()
    {
        SearchResultsText = _localization.Get("Help.SearchResults", FilteredTopics.Count);
    }
}
