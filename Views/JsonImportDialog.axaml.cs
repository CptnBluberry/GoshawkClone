using Avalonia.Controls;
using CBE_Speaker_Manager.ViewModels;

namespace CBE_Speaker_Manager.Views;

public partial class JsonImportDialog : Window
{
    public JsonImportDialog()
    {
        InitializeComponent();
        this.DataContext = new JsonImportViewModel(this);
    }
}
