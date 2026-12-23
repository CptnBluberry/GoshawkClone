using Avalonia.Controls;
using Avalonia.Interactivity;
using System;

namespace CBE_Speaker_Manager.Views;

public partial class DeleteConfirmationDialog : Window
{
    public event EventHandler<bool>? DialogClosed;
    
    public DeleteConfirmationDialog(string message)
    {
        InitializeComponent();
        MessageText.Text = message;
    }
    
    private void OnCancel(object sender, RoutedEventArgs e)
    {
        DialogClosed?.Invoke(this, false);
        Close();
    }
    
    private void OnDelete(object sender, RoutedEventArgs e)
    {
        DialogClosed?.Invoke(this, true);
        Close();
    }
}
