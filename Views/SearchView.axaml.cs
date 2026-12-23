using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Controls.ApplicationLifetimes;
using CBE_Speaker_Manager.ViewModels;
using System.Threading.Tasks;

namespace CBE_Speaker_Manager.Views;

public partial class SearchView : UserControl
{
    private readonly SearchViewModel _viewModel;
    private int _speakerToDeleteId;
    
    public SearchView()
    {
        InitializeComponent();
        
        _viewModel = new SearchViewModel();
        this.DataContext = _viewModel;
        
        // Subscribe to the AddSpeaker event
        _viewModel.AddSpeakerRequested += OnAddSpeakerRequested;
        _viewModel.EditSpeakerRequested += OnEditSpeakerRequested;
        _viewModel.ShowDeleteConfirmation += OnShowDeleteConfirmation;
    }
    
    private void OnAddSpeakerRequested()
    {
        // Open the Add/Edit Speaker dialog
        var window = TopLevel.GetTopLevel(this) as Window;
        if (window != null)
        {
            var dialog = new AddEditSpeakerWindow();
            
            // Subscribe to the dialog being closed
            dialog.Closed += (s, e) =>
            {
                // Get the save result from the window's DataContext
                if (dialog.DataContext is AddEditSpeakerViewModel vm)
                {
                    // Check if we can determine if a save occurred
                    // For now, always refresh - the ViewModel status message will indicate success/failure
                    _ = _viewModel.SearchAsync();
                }
            };
            
            dialog.ShowDialog(window);
        }
    }
    
    private void OnEditSpeakerRequested(int speakerId)
    {
        // Open the Add/Edit Speaker dialog in edit mode
        var window = TopLevel.GetTopLevel(this) as Window;
        if (window != null)
        {
            var dialog = new AddEditSpeakerWindow(speakerId);
            
            // Subscribe to the dialog being closed
            dialog.Closed += (s, e) =>
            {
                // Always refresh search after edit to show updated data
                _ = _viewModel.SearchAsync();
            };
            
            dialog.ShowDialog(window);
        }
    }
    
    private void OnShowDeleteConfirmation(int speakerId, string message)
    {
        _speakerToDeleteId = speakerId;
        var window = TopLevel.GetTopLevel(this) as Window;
        if (window == null) return;
        
        // Create a simple confirmation dialog
        var dialog = new DeleteConfirmationDialog(message);
        dialog.DialogClosed += (s, confirmed) =>
        {
            if (confirmed == true)
            {
                _ = _viewModel.ExecuteDeleteAsync(speakerId);
            }
            else
            {
                _viewModel.StatusMessage = "Delete cancelled";
            }
            _speakerToDeleteId = 0;
        };
        
        dialog.ShowDialog(window);
    }
    
    public void OnDeleteConfirmed(bool confirmed)
    {
        if (confirmed && _speakerToDeleteId > 0)
        {
            _ = _viewModel.ExecuteDeleteAsync(_speakerToDeleteId);
            _speakerToDeleteId = 0;
        }
    }
}
