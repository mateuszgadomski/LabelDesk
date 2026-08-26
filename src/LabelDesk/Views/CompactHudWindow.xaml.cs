using System.Windows;
using System.Windows.Input;
using LabelDesk.ViewModels;

namespace LabelDesk.Views;

public partial class CompactHudWindow : Window
{
    public CompactHudWindow(PrintViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Left = 24;
        Top = 24;
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }
}

