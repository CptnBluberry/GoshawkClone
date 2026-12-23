using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using CBE_Speaker_Manager.ViewModels;
using System;
using System.Threading.Tasks;

namespace CBE_Speaker_Manager.Views;

public partial class ImportView : UserControl
{
    private readonly ImportViewModel _viewModel;

    public ImportView()
    {
        InitializeComponent();
        
        _viewModel = new ImportViewModel();
        this.DataContext = _viewModel;
    }

    private async void OnBrowseFilesClicked(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null) return;

        try
        {
            // Open file picker - Avalonia 12 API
            var filePaths = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Select Document to Import",
                AllowMultiple = false
            });

            if (filePaths.Count > 0)
            {
                var filePath = filePaths[0].Path.LocalPath;
                var fileName = System.IO.Path.GetFileName(filePath);
                
                _viewModel.CurrentFileName = fileName;
                _viewModel.StatusMessage = $"Selected: {fileName}";
                
                // Store the full path for the import operation
                _viewModel.SetSelectedFilePath(filePath);
            }
        }
        catch (Exception ex)
        {
            _viewModel.StatusMessage = $"Error selecting file: {ex.Message}";
        }
    }

    private void OnReviewClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.CommandParameter is ImportSessionViewModel session)
        {
            // Create the review view with the same ViewModel instance (shares data)
            var reviewView = new ImportReviewView();
            var reviewViewModel = (ImportViewModel)reviewView.DataContext;
            
            // Set the selected session on the review view model
            reviewViewModel.SelectedSession = session;
            
            // Open ImportReviewView as a window
            var reviewWindow = new Window
            {
                Title = $"Review: {session.FileName}",
                Width = 1200,
                Height = 800,
                Content = reviewView
            };
            reviewWindow.Show();
            
            // Update status message
            _viewModel.StatusMessage = $"Opened review window for: {session.FileName} ({session.Speakers.Count} speakers)";
        }
    }
}