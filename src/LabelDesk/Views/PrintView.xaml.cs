using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using LabelDesk.Models;
using LabelDesk.ViewModels;

namespace LabelDesk.Views;

public partial class PrintView : UserControl
{
    private DateTime _lastKeyUtc = DateTime.MinValue;
    private int _rapidKeyCount;
    private int _quantitySnapshot = 1;
    private bool _wedgeActive;

    public PrintView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => TryFocusScan();
        PreviewTextInput += OnPreviewTextInput;
    }

    private bool IsScannerMode =>
        DataContext is PrintViewModel { BarcodeInputMode: BarcodeInputMode.Scanner };

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is PrintViewModel oldVm)
            oldVm.PropertyChanged -= OnVmPropertyChanged;
        if (e.NewValue is PrintViewModel newVm)
        {
            newVm.PropertyChanged += OnVmPropertyChanged;
            newVm.ApplyInputMode();
            TryFocusScan();
        }
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PrintViewModel.RequestScanFocus) or nameof(PrintViewModel.IsEditMode)
            or nameof(PrintViewModel.BarcodeInputMode) or nameof(PrintViewModel.IsCompactMode))
            TryFocusScan();
    }

    private void OnScanLoaded(object sender, RoutedEventArgs e) => TryFocusScan();

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible)
            TryFocusScan();
    }

    private void TryFocusScan()
    {
        if (DataContext is PrintViewModel vm)
            vm.ApplyInputMode();

        if (!IsScannerMode && DataContext is PrintViewModel { ScanText.Length: > 0 })
            return;

        FocusScan();
    }

    private void FocusScan()
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (!IsVisible)
                return;

            ScanBox.Focus();
            Keyboard.Focus(ScanBox);
            ScanBox.CaretIndex = ScanBox.Text?.Length ?? 0;
        }, DispatcherPriority.Input);
    }

    private void OnQuantityGotFocus(object sender, RoutedEventArgs e)
    {
        _wedgeActive = false;
        _rapidKeyCount = 0;
        _lastKeyUtc = DateTime.MinValue;
        if (DataContext is PrintViewModel vm)
            _quantitySnapshot = vm.Quantity;

        Dispatcher.BeginInvoke(() =>
        {
            if (ReferenceEquals(Keyboard.FocusedElement, QuantityBox))
                QuantityBox.SelectAll();
        }, DispatcherPriority.Input);
    }

    private void OnQuantityLostFocus(object sender, RoutedEventArgs e)
    {
        _wedgeActive = false;
        if (!IsScannerMode)
            return;

        if (DataContext is PrintViewModel { IsEditDialogOpen: false })
            FocusScan();
    }

    private void OnPreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (DataContext is not PrintViewModel vm || vm.IsEditDialogOpen)
            return;

        if (!IsScannerMode)
            return;

        if (ReferenceEquals(Keyboard.FocusedElement, ScanBox))
        {
            _wedgeActive = false;
            return;
        }

        if (!ReferenceEquals(Keyboard.FocusedElement, QuantityBox))
            return;

        var now = DateTime.UtcNow;
        var gapMs = (now - _lastKeyUtc).TotalMilliseconds;
        _lastKeyUtc = now;

        if (gapMs >= 60)
            _rapidKeyCount = 1;
        else
            _rapidKeyCount++;

        if (_wedgeActive)
        {
            e.Handled = true;
            AppendScanText(vm, e.Text);
            return;
        }

        if (_rapidKeyCount >= 3)
        {
            e.Handled = true;
            StartWedge(vm, e.Text);
            return;
        }

        if (e.Text.Length == 1 && char.IsDigit(e.Text[0]))
            return;

        e.Handled = true;
    }

    private void StartWedge(PrintViewModel vm, string nextText)
    {
        _wedgeActive = true;
        var leaked = QuantityBox.Text ?? string.Empty;
        vm.Quantity = Math.Max(1, _quantitySnapshot);
        FocusScan();
        vm.ScanText = leaked + nextText;
        ScanBox.CaretIndex = vm.ScanText.Length;
    }

    private void AppendScanText(PrintViewModel vm, string text)
    {
        FocusScan();
        vm.ScanText += text;
        ScanBox.CaretIndex = vm.ScanText.Length;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not PrintViewModel vm || vm.IsEditDialogOpen)
            return;

        if (e.Key == Key.B)
        {
            if (!string.IsNullOrWhiteSpace(vm.ScanText))
                return;

            vm.ToggleCompactModeCommand.Execute(null);
            e.Handled = true;
            _wedgeActive = false;
            return;
        }

        if (e.Key == Key.E)
        {
            if (!string.IsNullOrWhiteSpace(vm.ScanText))
                return;

            vm.ToggleEditModeCommand.Execute(null);
            e.Handled = true;
            _wedgeActive = false;
            if (IsScannerMode)
                FocusScan();
            return;
        }

        if (e.Key is Key.Return or Key.Enter)
        {
            if (!string.IsNullOrWhiteSpace(vm.ScanText)
                && !ReferenceEquals(Keyboard.FocusedElement, ScanBox))
            {
                e.Handled = true;
                _wedgeActive = false;
                if (IsScannerMode)
                    FocusScan();
                vm.SubmitScanCommand.Execute(null);
                return;
            }

            if (ReferenceEquals(Keyboard.FocusedElement, QuantityBox) && IsScannerMode)
            {
                e.Handled = true;
                _wedgeActive = false;
                FocusScan();
            }
        }
    }

    private void OnEditModeRowClicked(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not PrintViewModel vm || vm.IsEditDialogOpen)
            return;
        vm.ToggleEditModeCommand.Execute(null);
        _wedgeActive = false;
        if (IsScannerMode)
            FocusScan();
    }

    private void OnQueuePreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is ScrollViewer scv)
        {
            scv.ScrollToVerticalOffset(scv.VerticalOffset - (e.Delta / 3.0));
            e.Handled = true;
        }
    }
}
