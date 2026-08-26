using System.Collections;
using System.Windows;
using System.Windows.Controls;
using LabelDesk.Ui;

namespace LabelDesk.Controls;

public partial class TipGuidePanel : UserControl
{
    public static readonly DependencyProperty ProgressProperty =
        DependencyProperty.Register(nameof(Progress), typeof(string), typeof(TipGuidePanel),
            new PropertyMetadata(string.Empty, OnHeaderTextChanged));

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(TipGuidePanel),
            new PropertyMetadata(string.Empty, OnHeaderTextChanged));

    public static readonly DependencyProperty ItemsProperty =
        DependencyProperty.Register(nameof(Items), typeof(IEnumerable), typeof(TipGuidePanel),
            new PropertyMetadata(null, OnItemsChanged));

    public static readonly DependencyProperty GuideLayoutProperty =
        DependencyProperty.Register(nameof(GuideLayout), typeof(TipGuideLayout), typeof(TipGuidePanel),
            new PropertyMetadata(TipGuideLayout.Rail, OnGuideLayoutChanged));

    public TipGuidePanel()
    {
        InitializeComponent();
        Loaded += (_, _) => ApplyLayoutVisuals();
    }

    public string Progress
    {
        get => (string)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public IEnumerable? Items
    {
        get => (IEnumerable?)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    public TipGuideLayout GuideLayout
    {
        get => (TipGuideLayout)GetValue(GuideLayoutProperty);
        set => SetValue(GuideLayoutProperty, value);
    }

    private static void OnHeaderTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TipGuidePanel panel)
            panel.ApplyHeaderDividerVisibility();
    }

    private static void OnItemsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TipGuidePanel panel)
            panel.RefreshDividers();
    }

    private static void OnGuideLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TipGuidePanel panel)
            panel.ApplyLayoutVisuals();
    }

    private void ApplyHeaderDividerVisibility()
    {
        var hasTitle = !string.IsNullOrWhiteSpace(Title);
        var hasProgress = !string.IsNullOrWhiteSpace(Progress);
        var hasHeader = hasTitle || hasProgress;

        if (HeaderDivider is not null)
            HeaderDivider.Visibility = hasTitle && hasProgress ? Visibility.Visible : Visibility.Collapsed;

        if (HeaderBottomSeparator is not null)
        {
            var banner = GuideLayout == TipGuideLayout.Banner;
            HeaderBottomSeparator.Visibility = hasHeader ? Visibility.Visible : Visibility.Collapsed;
            HeaderBottomSeparator.Margin = banner ? new Thickness(14, 8, 14, 10) : new Thickness(0, 8, 0, 10);
        }
    }

    private void RefreshDividers()
    {
        if (Items is null)
            return;

        var list = new List<TipGuideItem>();
        foreach (var item in Items)
        {
            if (item is TipGuideItem guideItem)
                list.Add(guideItem);
        }

        for (var i = 0; i < list.Count; i++)
            list[i].ShowDivider = i < list.Count - 1;
    }

    private void ApplyLayoutVisuals()
    {
        if (RootBorder is null || HeaderBlock is null || ItemsHost is null)
            return;

        RefreshDividers();
        ApplyHeaderDividerVisibility();

        var banner = GuideLayout == TipGuideLayout.Banner;
        RootBorder.Style = (Style)FindResource(banner ? "OnboardingBannerStyle" : "OnboardingPanelStyle");

        // Rail: title above tips (full width list).
        // Banner: header on top full width, tips in one horizontal row spanning the panel.
        DockPanel.SetDock(HeaderBlock, Dock.Top);
        HeaderBlock.Orientation = Orientation.Horizontal;
        HeaderBlock.Margin = banner ? new Thickness(14, 0, 14, 0) : new Thickness(0, 0, 0, 0);
        HeaderBlock.VerticalAlignment = VerticalAlignment.Top;
        HeaderBlock.MaxWidth = double.PositiveInfinity;
        HeaderBlock.HorizontalAlignment = HorizontalAlignment.Stretch;

        if (TitleText is not null)
        {
            TitleText.Margin = new Thickness(0);
            TitleText.VerticalAlignment = VerticalAlignment.Center;
        }
        if (ProgressText is not null)
        {
            ProgressText.Margin = new Thickness(0);
            ProgressText.VerticalAlignment = VerticalAlignment.Center;
        }

        ItemsHost.ItemsPanel = (ItemsPanelTemplate)FindResource(
            banner ? "TipGuideBannerItemsPanel" : "TipGuideRailItemsPanel");
        ItemsHost.ItemTemplate = (DataTemplate)FindResource(
            banner ? "TipGuideBannerItemTemplate" : "TipGuideRailItemTemplate");
        ItemsHost.VerticalAlignment = banner ? VerticalAlignment.Top : VerticalAlignment.Center;
        ItemsHost.HorizontalAlignment = HorizontalAlignment.Stretch;
        RootBorder.VerticalAlignment = banner ? VerticalAlignment.Top : VerticalAlignment.Stretch;
    }
}
