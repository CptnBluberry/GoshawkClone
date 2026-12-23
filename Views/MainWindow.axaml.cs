using Avalonia.Controls;
using CBE_Speaker_Manager.ViewModels;

namespace CBE_Speaker_Manager.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }
    
    private void OnGoToSearchClick(object sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        // Switch to the Search tab
        MainTabControl.SelectedIndex = 1; // Search is the second tab (index 1)
    }

    private void OnImportJsonClick(object sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        // Switch to Data tab
        MainTabControl.SelectedIndex = 3; // Data is the fourth tab (index 3)
        
        // Open the dialog through the DataViewModel
        var selectedTab = MainTabControl.SelectedItem as Avalonia.Controls.TabItem;
        if (selectedTab?.Content is DataView dataView && dataView.DataContext is DataViewModel vm)
        {
            vm.OpenJsonImportDialogCommand.Execute(null);
        }
    }

    private void OnImportDocsClick(object sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        // Switch to Data tab
        MainTabControl.SelectedIndex = 3; // Data is the fourth tab (index 3)
        
        // Open the dialog through the DataViewModel
        var selectedTab = MainTabControl.SelectedItem as Avalonia.Controls.TabItem;
        if (selectedTab?.Content is DataView dataView && dataView.DataContext is DataViewModel vm)
        {
            vm.OpenMindRouterImportDialogCommand.Execute(null);
        }
    }
}