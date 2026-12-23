using Avalonia.Controls;
using Avalonia.Input;
using CBE_Speaker_Manager.ViewModels;

namespace CBE_Speaker_Manager.Views;

public partial class ImportReviewView : UserControl
{
    public ImportReviewView()
    {
        InitializeComponent();
        
        // Set up the ViewModel
        this.DataContext = new ImportViewModel();
    }
}