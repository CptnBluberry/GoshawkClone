using Avalonia.Controls;
using CBE_Speaker_Manager.ViewModels;

namespace CBE_Speaker_Manager.Views;

public partial class ProgramsDialog : Window
{
    private readonly ProgramsViewModel _viewModel;
    
    public ProgramsDialog()
    {
        InitializeComponent();
        _viewModel = new ProgramsViewModel();
        DataContext = _viewModel;
    }
    
    private void CloseButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        Close();
    }
}
