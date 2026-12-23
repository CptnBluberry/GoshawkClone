using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using CBE_Speaker_Manager.ViewModels;

namespace CBE_Speaker_Manager.Views;

public partial class SessionDialog : Window
{
    public SessionDialog()
    {
        InitializeComponent();
    }
    
    public SessionDialog(SessionDialogViewModel viewModel) : this()
    {
        DataContext = viewModel;
        
        // Wire up the RequestClose event
        viewModel.RequestClose += (sender, shouldSave) =>
        {
            if (shouldSave)
            {
                // Save was already called by the ViewModel
                // Just close the window
                Close();
            }
            else
            {
                // Cancel - just close without saving
                Close();
            }
        };
    }
    
    private void OnSpeakerItemPointerEntered(object sender, PointerEventArgs e)
    {
        if (sender is Border border)
        {
            border.Background = new SolidColorBrush(Color.Parse("#2D6B4D"));
        }
    }
    
    private void OnSpeakerItemPointerExited(object sender, PointerEventArgs e)
    {
        if (sender is Border border)
        {
            border.Background = new SolidColorBrush(Color.Parse("#1D523D"));
        }
    }
    
    private void OnSpeakerItemTapped(object sender, TappedEventArgs e)
    {
        if (sender is Border border && border.DataContext is Models.Speaker speaker)
        {
            var viewModel = DataContext as SessionDialogViewModel;
            viewModel?.AddSpeakerCommand.Execute(speaker);
        }
    }
}
