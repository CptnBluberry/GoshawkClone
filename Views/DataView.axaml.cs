using Avalonia.Controls;
using CBE_Speaker_Manager.ViewModels;

namespace CBE_Speaker_Manager.Views;

public partial class DataView : UserControl
{
    private readonly DataViewModel _viewModel;
    
    public DataView()
    {
        InitializeComponent();
        _viewModel = new DataViewModel();
        DataContext = _viewModel;
        _viewModel.LoadDataAsync();
    }
}
