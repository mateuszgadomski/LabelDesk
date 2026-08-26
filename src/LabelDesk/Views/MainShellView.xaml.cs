using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using LabelDesk.ViewModels;

namespace LabelDesk.Views;

public partial class MainShellView : Window
{
    private readonly CompactHudWindow _hudWindow;

    public MainShellView(MainShellViewModel viewModel, CompactHudWindow hudWindow)
    {
        InitializeComponent();
        DataContext = viewModel;
        _hudWindow = hudWindow;
        viewModel.InitializeTheme();

        viewModel.Print.CompactModeChanged += OnCompactModeChanged;
        viewModel.Print.PropertyChanged += OnPrintPropertyChanged;

        Activated += OnWindowActivated;
        PreviewKeyDown += OnWindowPreviewKeyDown;
    }

    private void OnWindowActivated(object? sender, EventArgs e)
    {
        if (DataContext is MainShellViewModel vm && vm.CurrentViewKey == "Print")
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
            {
                vm.Print.FocusScan();
            });
        }
    }

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not MainShellViewModel vm) return;
        if (vm.CurrentViewKey != "Print" || vm.Print.IsEditDialogOpen || vm.Print.IsCompactMode) return;

        if (e.Key == Key.B)
        {
            if (string.IsNullOrWhiteSpace(vm.Print.ScanText))
            {
                vm.Print.ToggleCompactModeCommand.Execute(null);
                e.Handled = true;
            }
        }
        else if (e.Key == Key.E)
        {
            if (string.IsNullOrWhiteSpace(vm.Print.ScanText))
            {
                vm.Print.ToggleEditModeCommand.Execute(null);
                e.Handled = true;
            }
        }
    }

    private void OnPrintPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (DataContext is MainShellViewModel vm && vm.Print.IsCompactMode)
        {
            if (e.PropertyName == nameof(PrintViewModel.IsEditDialogOpen))
            {
                if (vm.Print.IsEditDialogOpen)
                {
                    _hudWindow.Hide();
                    BringToFrontAndActivate();
                }
                else
                {
                    Hide();
                    _hudWindow.Show();
                }
            }
        }
    }

    private void OnCompactModeChanged(object? sender, bool isCompact)
    {
        if (isCompact)
        {
            Hide();
            _hudWindow.Show();
        }
        else
        {
            _hudWindow.Hide();
            BringToFrontAndActivate();
        }
    }

    private void BringToFrontAndActivate()
    {
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;

        Show();

        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            var foregroundHwnd = GetForegroundWindow();
            var currentThreadId = GetCurrentThreadId();
            var foregroundThreadId = GetWindowThreadProcessId(foregroundHwnd, IntPtr.Zero);

            if (foregroundThreadId != 0 && foregroundThreadId != currentThreadId)
            {
                AttachThreadInput(foregroundThreadId, currentThreadId, true);
                SetForegroundWindow(hwnd);
                BringWindowToTop(hwnd);
                ShowWindow(hwnd, 9); // SW_RESTORE
                AttachThreadInput(foregroundThreadId, currentThreadId, false);
            }
            else
            {
                SetForegroundWindow(hwnd);
                BringWindowToTop(hwnd);
                ShowWindow(hwnd, 9);
            }
        }

        Topmost = true;
        Topmost = false;
        Focus();
        Activate();

        if (DataContext is MainShellViewModel vm)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
            {
                vm.Print.FocusScan();
            });
        }
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, IntPtr processId);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool BringWindowToTop(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    protected override void OnClosed(EventArgs e)
    {
        _hudWindow.Close();
        base.OnClosed(e);
    }
}
