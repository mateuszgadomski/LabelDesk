using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using LabelDesk.Models;
using LabelDesk.Services;
using LabelDesk.ViewModels;

namespace LabelDesk.Views;

public partial class LayoutEditorView : UserControl
{
    private static readonly Duration HoverFadeDuration = new(TimeSpan.FromMilliseconds(110));
    private static readonly Duration SelectionFadeDuration = new(TimeSpan.FromMilliseconds(140));
    private static readonly IEasingFunction InteractionEasing = new CubicEase { EasingMode = EasingMode.EaseOut };

    public LayoutEditorView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Focusable = true;
    }

    private LayoutEditorViewModel? Vm => DataContext as LayoutEditorViewModel;

    private void OnFontSizeLostFocus(object sender, RoutedEventArgs e) => Vm?.CommitFontSizeEdit();
    private void OnPrefixFontSizeLostFocus(object sender, RoutedEventArgs e) => Vm?.CommitPrefixFontSizeEdit();
    private void OnRowGapLostFocus(object sender, RoutedEventArgs e) => Vm?.CommitRowGapPercentEdit();
    private void OnColumnGapLostFocus(object sender, RoutedEventArgs e) => Vm?.CommitColumnGapPercentEdit();
    private void OnEditGapLostFocus(object sender, RoutedEventArgs e) => Vm?.CommitEditGapPercentEdit();

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is LayoutEditorViewModel oldVm)
        {
            oldVm.PropertyChanged -= OnVmChanged;
            oldVm.Rows.CollectionChanged -= OnRowsChanged;
        }

        if (e.NewValue is LayoutEditorViewModel newVm)
        {
            newVm.PropertyChanged += OnVmChanged;
            newVm.Rows.CollectionChanged += OnRowsChanged;
            RebuildHierarchy();
            Redraw();
        }
    }

    private void OnVmChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (Vm is null || Vm.SuppressLayoutUiRefresh)
            return;

        var name = e.PropertyName;
        if (name is nameof(LayoutEditorViewModel.Rows)
            or nameof(LayoutEditorViewModel.SelectedRow)
            or nameof(LayoutEditorViewModel.SelectedElement)
            or nameof(LayoutEditorViewModel.SelectionScope)
            or nameof(LayoutEditorViewModel.LayoutNodeLabel)
            or nameof(LayoutEditorViewModel.RowNodeFormat)
            or nameof(LayoutEditorViewModel.HierarchyTitle)
            or nameof(LayoutEditorViewModel.IsPreviewOnly)
            or nameof(LayoutEditorViewModel.ShowEditorChrome)
            or nameof(LayoutEditorViewModel.SuppressLayoutUiRefresh)
            or null)
            RebuildHierarchy();

        if (ShouldRedraw(name))
            Redraw();
    }

    private void OnRowsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (Vm is null || Vm.SuppressLayoutUiRefresh)
            return;

        RebuildHierarchy();
        Redraw();
    }

    private static bool ShouldRedraw(string? name) =>
        name is null
            or nameof(LayoutEditorViewModel.Rows)
            or nameof(LayoutEditorViewModel.CanvasWidth)
            or nameof(LayoutEditorViewModel.CanvasHeight)
            or nameof(LayoutEditorViewModel.SelectedRow)
            or nameof(LayoutEditorViewModel.SelectedElement)
            or nameof(LayoutEditorViewModel.SelectionScope)
            or nameof(LayoutEditorViewModel.MarginTopPercent)
            or nameof(LayoutEditorViewModel.MarginBottomPercent)
            or nameof(LayoutEditorViewModel.MarginLeftPercent)
            or nameof(LayoutEditorViewModel.MarginRightPercent)
            or nameof(LayoutEditorViewModel.RowGapPercent)
            or nameof(LayoutEditorViewModel.ColumnGapPercent)
            or nameof(LayoutEditorViewModel.EditLayoutVerticalAlignment)
            or nameof(LayoutEditorViewModel.SampleValues)
            or nameof(LayoutEditorViewModel.SelectedPreviewSource)
            or nameof(LayoutEditorViewModel.IsPreviewOnly)
            or nameof(LayoutEditorViewModel.SuppressLayoutUiRefresh);

    private void RebuildHierarchy()
    {
        if (Vm is null || Vm.IsPreviewOnly)
        {
            HierarchyPanel.Children.Clear();
            return;
        }

        HierarchyPanel.Children.Clear();

        var layoutSelected = Vm.SelectionScope == LayoutSelectionScope.Layout;
        var layoutCard = new Border
        {
            Background = layoutSelected
                ? TryFindResource("AccentSubtleBrush") as Brush ?? Brushes.Transparent
                : TryFindResource("StructureLayoutBrush") as Brush ?? Brushes.Transparent,
            BorderBrush = layoutSelected
                ? TryFindResource("AccentBrush") as Brush ?? Brushes.SteelBlue
                : TryFindResource("BorderBrush") as Brush ?? Brushes.Gray,
            BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 8, 10, 8),
            Margin = new Thickness(0, 0, 0, 0)
        };
        ApplySelectionFade(layoutCard, layoutSelected);
        ApplyHoverFade(
            layoutCard,
            () => Vm?.SelectionScope == LayoutSelectionScope.Layout,
            hoverOpacity: HoverOpacity(0.96, 0.90));

        var layoutStack = new StackPanel();
        layoutStack.Children.Add(CreateTreeNode(
            Vm.LayoutNodeLabel,
            layoutSelected,
            isRoot: false,
            indent: 0,
            () => Vm.SelectLayoutScopeCommand.Execute(null),
            flat: true));

        for (var i = 0; i < Vm.Rows.Count; i++)
        {
            var row = Vm.Rows[i];
            var rowSelected = Vm.SelectionScope == LayoutSelectionScope.Row && ReferenceEquals(Vm.SelectedRow, row);
            var rowCard = new Border
            {
                Background = rowSelected
                    ? TryFindResource("AccentSubtleBrush") as Brush ?? Brushes.Transparent
                    : TryFindResource("StructureRowBrush") as Brush ?? Brushes.Transparent,
                BorderBrush = rowSelected
                    ? TryFindResource("AccentBrush") as Brush ?? Brushes.SteelBlue
                    : TryFindResource("BorderBrush") as Brush ?? Brushes.Gray,
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 6, 0, 0)
            };
            ApplySelectionFade(rowCard, rowSelected);
            ApplyHoverFade(
                rowCard,
                () => Vm?.SelectionScope == LayoutSelectionScope.Row && ReferenceEquals(Vm.SelectedRow, row),
                hoverOpacity: HoverOpacity(0.96, 0.90));

            var rowStack = new StackPanel();
            rowStack.Children.Add(CreateTreeNode(
                Vm.FormatRowTitle(i),
                rowSelected,
                isRoot: false,
                indent: 0,
                () => Vm.SelectRowScopeCommand.Execute(row),
                flat: true));

            for (var c = 0; c < row.Columns.Count; c++)
            {
                var element = row.Columns[c];
                var elSelected = Vm.SelectionScope == LayoutSelectionScope.Element
                                 && ReferenceEquals(Vm.SelectedElement, element);
                var label = string.IsNullOrWhiteSpace(element.FieldKey) ? "…" : element.FieldKey;
                rowStack.Children.Add(CreateTreeNode(
                    label,
                    elSelected,
                    isRoot: false,
                    indent: 0,
                    () => Vm.SelectSlot(row, element),
                    flat: true,
                    nested: true));
            }

            rowCard.Child = rowStack;
            rowCard.MouseLeftButtonDown += (_, e) =>
            {
                if (e.OriginalSource is DependencyObject src
                    && (src is Button || FindAncestorButton(src) is not null))
                    return;
                Vm.SelectRowScopeCommand.Execute(row);
                e.Handled = true;
            };
            layoutStack.Children.Add(rowCard);
        }

        layoutCard.Child = layoutStack;
        layoutCard.MouseLeftButtonDown += (_, e) =>
        {
            if (e.OriginalSource is DependencyObject src
                && (src is Button || FindAncestorButton(src) is not null))
                return;
            Vm.SelectLayoutScopeCommand.Execute(null);
            e.Handled = true;
        };
        HierarchyPanel.Children.Add(layoutCard);
    }

    private static Button? FindAncestorButton(DependencyObject? start)
    {
        while (start is not null)
        {
            if (start is Button b)
                return b;
            start = VisualTreeHelper.GetParent(start);
        }

        return null;
    }

    private FrameworkElement CreateTreeNode(
        string text,
        bool selected,
        bool isRoot,
        double indent,
        Action onClick,
        bool flat = false,
        bool nested = false)
    {
        var activeText = TryFindResource("TabSelectedTextBrush") as Brush
                         ?? TryFindResource("PrimaryText") as Brush
                         ?? Brushes.Black;
        var centerContent = flat || nested;
        var label = new TextBlock
        {
            Text = text,
            FontWeight = nested ? FontWeights.Normal : FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = centerContent ? TextAlignment.Center : TextAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = selected ? activeText : TryFindResource("PrimaryText") as Brush ?? Brushes.Black
        };

        var textStack = new StackPanel();
        textStack.Children.Add(label);

        var btn = new Button
        {
            Content = textStack,
            HorizontalContentAlignment = centerContent ? HorizontalAlignment.Center : HorizontalAlignment.Left,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Padding = nested ? new Thickness(10, 5, 10, 5) : new Thickness(10, 8, 10, 8),
            Margin = new Thickness(indent, nested ? 4 : 0, 0, flat ? 0 : 8),
            Cursor = Cursors.Hand,
            BorderThickness = new Thickness((nested || isRoot) ? 2 : 0),
            BorderBrush = selected
                ? TryFindResource("AccentBrush") as Brush ?? Brushes.SteelBlue
                : TryFindResource("BorderBrush") as Brush ?? Brushes.Gray,
            Background = selected && (isRoot || nested)
                ? TryFindResource("AccentSubtleBrush") as Brush ?? Brushes.Transparent
                : isRoot
                    ? TryFindResource("StructureLayoutBrush") as Brush ?? Brushes.Transparent
                    : nested
                        ? TryFindResource("StructureFieldBrush") as Brush ?? Brushes.Transparent
                        : Brushes.Transparent,
            Foreground = TryFindResource("PrimaryText") as Brush ?? Brushes.Black
        };
        ApplySelectionFade(btn, selected);
        ApplyHoverFade(btn, () => selected, hoverOpacity: nested ? HoverOpacity(0.94, 0.88) : HoverOpacity(0.96, 0.90));

        if (isRoot)
            btn.BorderThickness = new Thickness(2);

        if (nested)
            btn.BorderThickness = new Thickness(2);

        if (flat && !nested)
        {
            btn.BorderThickness = new Thickness(0);
            btn.Background = Brushes.Transparent;
            btn.Padding = new Thickness(2, 2, 2, 6);
        }

        btn.Click += (_, _) => onClick();
        return btn;
    }

    private void Redraw()
    {
        PreviewCanvas.Children.Clear();
        PreviewCanvas.Background = ThemeBrush(
            "LabelPreviewCanvasBrush",
            Color.FromRgb(253, 253, 253),
            Color.FromRgb(35, 35, 35));
        if (Vm is null)
            return;

        DrawMarginShade();
        DrawMarginFrame();

        var contentLeft = Vm.ContentLeft;
        var contentTop = Vm.ContentTop;
        var contentHost = new Canvas
        {
            Width = Math.Max(1, Vm.ContentWidth),
            Height = Math.Max(1, Vm.ContentHeight),
            ClipToBounds = true
        };
        Canvas.SetLeft(contentHost, contentLeft);
        Canvas.SetTop(contentHost, contentTop);

        for (var rowIndex = 0; rowIndex < Vm.Rows.Count; rowIndex++)
        {
            var row = Vm.Rows[rowIndex];
            row.Normalize();
            var rowSelected = ReferenceEquals(row, Vm.SelectedRow)
                              && Vm.SelectionScope == LayoutSelectionScope.Row;
            var rowTop = Vm.ContentTop + row.YPercent / 100.0 * Vm.ContentHeight;
            var rowHeight = Math.Max(1, row.HeightPercent / 100.0 * Vm.ContentHeight);
            var (rowBandX, rowBandW) = row.ResolveBand(Vm.ContentLeft, Vm.ContentWidth);

            for (var colIndex = 0; colIndex < row.Columns.Count; colIndex++)
            {
                var element = row.Columns[colIndex];
                var (slotX, slotY, slotW, slotH) = Vm.GetSlotRect(rowIndex, colIndex);
                var (contentX, contentY, contentW, contentH) = Vm.GetElementContentRect(rowIndex, colIndex);
                var selected = ReferenceEquals(element, Vm.SelectedElement)
                               && Vm.SelectionScope == LayoutSelectionScope.Element;
                var rowHilite = rowSelected;

                var sampleParts = Vm.GetSampleTextParts(element);
                var padLeft = Math.Max(0, contentX - slotX);
                var padTop = Math.Max(0, contentY - slotY);
                var padRight = Math.Max(0, slotX + slotW - (contentX + contentW));
                var padBottom = Math.Max(0, slotY + slotH - (contentY + contentH));

                UIElement contentChild;
                if (element.Kind == LayoutElementKind.Barcode)
                {
                    contentChild = Vm.CreateBarcodePreview(element, contentW, contentH);
                }
                else
                {
                    var fontSize = Vm.GetPreviewFontDip(element);
                    var fontOpt = LabelFontCatalog.Resolve(element.FontFamily);
                    var tb = new TextBlock
                    {
                        FontSize = fontSize,
                        FontFamily = new FontFamily(fontOpt.PreviewFamily),
                        FontWeight = element.FontBold ? FontWeights.Bold : FontWeights.Normal,
                        FontStyle = element.FontItalic ? FontStyles.Italic : FontStyles.Normal,
                        TextDecorations = element.FontUnderline ? TextDecorations.Underline : null,
                        Margin = new Thickness(0),
                        TextWrapping = TextWrapping.Wrap,
                        VerticalAlignment = element.VerticalAlignment switch
                        {
                            LabelVerticalAlignment.Center => VerticalAlignment.Center,
                            LabelVerticalAlignment.Bottom => VerticalAlignment.Bottom,
                            _ => VerticalAlignment.Top
                        },
                        HorizontalAlignment = element.Alignment switch
                        {
                            LabelTextAlignment.Center => HorizontalAlignment.Center,
                            LabelTextAlignment.Right => HorizontalAlignment.Right,
                            _ => HorizontalAlignment.Left
                        },
                        TextAlignment = element.Alignment switch
                        {
                            LabelTextAlignment.Center => TextAlignment.Center,
                            LabelTextAlignment.Right => TextAlignment.Right,
                            _ => TextAlignment.Left
                        },
                        Foreground = ThemeBrush(
                            "PrimaryText",
                            Color.FromRgb(20, 24, 28),
                            Color.FromRgb(243, 243, 243)),
                        IsHitTestVisible = false,
                        MaxWidth = Math.Max(8, contentW)
                    };

                    if (sampleParts.HasGeneratedPrefix)
                    {
                        var prefixFont = LabelFontCatalog.Resolve(sampleParts.PrefixFontFamily);
                        var prefixSize = LabelFontMetrics.PreviewFontDip(
                            sampleParts.PrefixFontSizePt,
                            Vm.BuildMetricsLayout(),
                            Vm.CurrentPrintSize(),
                            Vm.CanvasHeight);
                        var prefixRun = new Run(sampleParts.PrefixText)
                        {
                            FontFamily = new FontFamily(prefixFont.PreviewFamily),
                            FontSize = prefixSize,
                            FontWeight = sampleParts.PrefixBold ? FontWeights.Bold : FontWeights.Normal,
                            FontStyle = sampleParts.PrefixItalic ? FontStyles.Italic : FontStyles.Normal,
                            TextDecorations = sampleParts.PrefixUnderline ? TextDecorations.Underline : null
                        };
                        tb.Inlines.Add(prefixRun);
                        if (sampleParts.PrefixOnNewLine)
                            tb.Inlines.Add(new LineBreak());
                        FormattedTextHelper.PopulateInlines(
                            tb.Inlines,
                            sampleParts.ValueText,
                            baseBold: element.FontBold,
                            baseItalic: element.FontItalic,
                            baseUnderline: element.FontUnderline);
                    }
                    else
                    {
                        FormattedTextHelper.PopulateInlines(
                            tb.Inlines,
                            sampleParts.FullText,
                            baseBold: element.FontBold,
                            baseItalic: element.FontItalic,
                            baseUnderline: element.FontUnderline);
                    }

                    contentChild = tb;
                }

                var content = new Border
                {
                    Background = element.Kind == LayoutElementKind.Barcode
                        ? Brushes.Transparent
                        : ThemeBrush(
                            "LabelPreviewSlotBrush",
                            Color.FromRgb(252, 252, 253),
                            Color.FromRgb(48, 48, 48)),
                    Child = contentChild as UIElement,
                    ClipToBounds = true,
                    IsHitTestVisible = false,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Stretch
                };

                var slot = new Border
                {
                    Width = Math.Max(8, slotW),
                    Height = Math.Max(8, slotH),
                    ClipToBounds = true,
                    Padding = new Thickness(padLeft, padTop, padRight, padBottom),
                    Background = element.HasElementMargin
                        ? ThemeBrush(
                            "LabelPreviewPadBrush",
                            Color.FromRgb(232, 243, 252),
                            Color.FromRgb(27, 58, 87))
                        : element.Kind == LayoutElementKind.Barcode
                            ? ThemeBrush(
                                "LabelPreviewBarcodeBrush",
                                Color.FromRgb(252, 252, 253),
                                Color.FromRgb(42, 42, 42))
                            : ThemeBrush(
                                "LabelPreviewSlotBrush",
                                Color.FromRgb(252, 252, 253),
                                Color.FromRgb(48, 48, 48)),
                    BorderBrush = selected
                        ? ThemeBrush("AccentBrush", Color.FromRgb(15, 108, 189), Color.FromRgb(15, 108, 189))
                        : rowHilite
                            ? ThemeBrush("AccentBrush", Color.FromRgb(15, 108, 189), Color.FromRgb(15, 108, 189))
                            : ThemeBrush("BorderBrush", Color.FromRgb(180, 190, 200), Color.FromRgb(63, 63, 63)),
                    BorderThickness = new Thickness(2),
                    CornerRadius = new CornerRadius(3),
                    Tag = new SlotTag(row, element),
                    Child = content,
                    Opacity = selected ? 1.0 : rowHilite ? 0.92 : 1.0
                };
                ApplySelectionFade(slot, selected || rowHilite);
                ApplyHoverFade(slot, () => selected || rowHilite, hoverOpacity: HoverOpacity(0.95, 0.89));

                Canvas.SetLeft(slot, slotX - contentLeft);
                Canvas.SetTop(slot, slotY - contentTop);
                contentHost.Children.Add(slot);
            }

            if (rowSelected)
            {
                var rowFrame = new Border
                {
                    Width = Math.Max(8, rowBandW),
                    Height = Math.Max(8, rowHeight),
                    BorderBrush = ThemeBrush("AccentBrush", Color.FromRgb(15, 108, 189), Color.FromRgb(126, 185, 230)),
                    BorderThickness = new Thickness(2),
                    CornerRadius = new CornerRadius(5),
                    Background = Brushes.Transparent,
                    IsHitTestVisible = false,
                    Opacity = 0.92
                };
                ApplySelectionFade(rowFrame, true);
                Canvas.SetLeft(rowFrame, rowBandX - contentLeft);
                Canvas.SetTop(rowFrame, rowTop - contentTop);
                contentHost.Children.Add(rowFrame);
            }

            if (row.DividerTop || row.DividerBottom)
            {
                var dividerBrush = ThemeBrush("PrimaryText", Color.FromRgb(20, 24, 28), Color.FromRgb(243, 243, 243));
                var thicknessPt = row.DividerThicknessPt > 0 ? row.DividerThicknessPt : 0.5;
                var dividerDip = Math.Max(1.0, Math.Round(thicknessPt * 1.33));
                var divWidthFrac = Math.Clamp((row.DividerWidthPercent > 0 ? row.DividerWidthPercent : 80.0), 1.0, 100.0) / 100.0;
                var divW = Math.Max(1.0, rowBandW * divWidthFrac);
                var divX = rowBandX + (rowBandW - divW) / 2.0;

                var topMarginDip = (row.DividerTop ? Math.Max(row.ClampedMarginTopPercent, 1.5) : row.ClampedMarginTopPercent) / 100.0 * Vm.ContentHeight;
                var bottomMarginDip = (row.DividerBottom ? Math.Max(row.ClampedMarginBottomPercent, 1.5) : row.ClampedMarginBottomPercent) / 100.0 * Vm.ContentHeight;
                var maxInsetDip = rowHeight * 0.3;
                topMarginDip = Math.Min(topMarginDip, maxInsetDip);
                bottomMarginDip = Math.Min(bottomMarginDip, maxInsetDip);

                if (row.DividerTop)
                {
                    var topDivider = new Rectangle
                    {
                        Width = divW,
                        Height = dividerDip,
                        Fill = dividerBrush,
                        IsHitTestVisible = false
                    };
                    var divY = rowTop + (topMarginDip / 2.0) - (dividerDip / 2.0);
                    Canvas.SetLeft(topDivider, divX - contentLeft);
                    Canvas.SetTop(topDivider, divY - contentTop);
                    contentHost.Children.Add(topDivider);
                }

                if (row.DividerBottom)
                {
                    var bottomDivider = new Rectangle
                    {
                        Width = divW,
                        Height = dividerDip,
                        Fill = dividerBrush,
                        IsHitTestVisible = false
                    };
                    var divY = (rowTop + rowHeight) - (bottomMarginDip / 2.0) - (dividerDip / 2.0);
                    Canvas.SetLeft(bottomDivider, divX - contentLeft);
                    Canvas.SetTop(bottomDivider, divY - contentTop);
                    contentHost.Children.Add(bottomDivider);
                }
            }
        }

        PreviewCanvas.Children.Add(contentHost);
    }

    private void DrawMarginShade()
    {
        if (Vm is null || !Vm.HasOuterMargin)
            return;

        var shade = new SolidColorBrush(Color.FromArgb(48, 120, 140, 160));
        var left = Vm.ContentLeft;
        var top = Vm.ContentTop;
        var right = left + Vm.ContentWidth;
        var bottom = top + Vm.ContentHeight;

        void AddBand(double x, double y, double w, double h)
        {
            if (w <= 0 || h <= 0)
                return;
            var band = new Rectangle
            {
                Width = w,
                Height = h,
                Fill = shade,
                IsHitTestVisible = false
            };
            Canvas.SetLeft(band, x);
            Canvas.SetTop(band, y);
            PreviewCanvas.Children.Add(band);
        }

        AddBand(0, 0, Vm.CanvasWidth, top);
        AddBand(0, bottom, Vm.CanvasWidth, Math.Max(0, Vm.CanvasHeight - bottom));
        AddBand(0, top, left, Math.Max(0, bottom - top));
        AddBand(right, top, Math.Max(0, Vm.CanvasWidth - right), Math.Max(0, bottom - top));
    }

    private void DrawMarginFrame()
    {
        if (Vm is null || !Vm.HasOuterMargin)
            return;

        // Sit in the margin band, outside the content/fields so dashes do not cut glyphs.
        const double outward = 5.5;
        var frame = new Rectangle
        {
            Width = Vm.ContentWidth + outward * 2,
            Height = Vm.ContentHeight + outward * 2,
            Stroke = ThemeBrush("AccentBrush", Color.FromRgb(90, 140, 190), Color.FromRgb(15, 108, 189)),
            StrokeThickness = 1.5,
            StrokeDashArray = new DoubleCollection { 4, 3 },
            Fill = Brushes.Transparent,
            IsHitTestVisible = false,
            Opacity = 0.85
        };
        Canvas.SetLeft(frame, Vm.ContentLeft - outward);
        Canvas.SetTop(frame, Vm.ContentTop - outward);
        PreviewCanvas.Children.Add(frame);
    }

    private Brush ThemeBrush(string key, Color lightFallback, Color darkFallback)
    {
        var resource = Application.Current?.TryFindResource(key) ?? TryFindResource(key);
        if (resource is SolidColorBrush solid)
            return new SolidColorBrush(solid.Color);
        if (resource is Brush brush)
            return brush;

        return new SolidColorBrush(Vm?.IsDarkTheme == true ? darkFallback : lightFallback);
    }

    private double HoverOpacity(double lightOpacity, double darkOpacity) =>
        Vm?.IsDarkTheme == true ? darkOpacity : lightOpacity;

    private static void ApplySelectionFade(UIElement element, bool selected)
    {
        if (!selected)
            return;

        element.Opacity = 0.82;
        AnimateOpacity(element, 1.0, SelectionFadeDuration);
    }

    private static void ApplyHoverFade(UIElement element, Func<bool> isSelected, double hoverOpacity)
    {
        element.MouseEnter += (_, _) =>
        {
            if (isSelected())
                return;
            AnimateOpacity(element, hoverOpacity, HoverFadeDuration);
        };
        element.MouseLeave += (_, _) =>
        {
            if (isSelected())
                return;
            AnimateOpacity(element, 1.0, HoverFadeDuration);
        };
    }

    private static void AnimateOpacity(UIElement element, double toOpacity, Duration duration)
    {
        var animation = new DoubleAnimation(toOpacity, duration)
        {
            EasingFunction = InteractionEasing,
            FillBehavior = FillBehavior.HoldEnd
        };
        element.BeginAnimation(OpacityProperty, animation, HandoffBehavior.SnapshotAndReplace);
    }

    private void OnCanvasMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (Vm is null || Vm.IsPreviewOnly)
            return;

        if (e.OriginalSource is FrameworkElement { Tag: SlotTag tag })
        {
            Vm.SelectSlot(tag.Row, tag.Element);
            PreviewCanvas.Focus();
            e.Handled = true;
        }
        else
        {
            Vm.SelectLayoutScopeCommand.Execute(null);
        }
    }

    private void OnCanvasMouseMove(object sender, MouseEventArgs e) => _ = (sender, e);

    private void OnCanvasMouseUp(object sender, MouseButtonEventArgs e) => _ = (sender, e);

    private void OnPreviewSourceFilterGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (Vm is null || Vm.IsPreviewSourcePickerOpen)
            return;
        Vm.TogglePreviewSourcePickerCommand.Execute(null);
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Delete || Vm is null || Vm.IsPreviewOnly)
            return;
        if (Keyboard.FocusedElement is TextBox)
            return;
        if (Vm.SelectedRow is null)
            return;

        Vm.DeleteRowCommand.Execute(null);
        e.Handled = true;
    }

    private sealed record SlotTag(LayoutRow Row, LayoutElement Element);
}
