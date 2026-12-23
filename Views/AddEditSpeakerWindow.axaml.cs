using Avalonia.Controls;
using CBE_Speaker_Manager.ViewModels;
using CBE_Speaker_Manager.Models;
using System;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace CBE_Speaker_Manager.Views;

public partial class AddEditSpeakerWindow : Window
{
    private readonly AddEditSpeakerViewModel _viewModel;
    private readonly CBEContext _context;
    
    public AddEditSpeakerWindow() : this(0)
    {
    }
    
    public AddEditSpeakerWindow(int speakerId)
    {
        InitializeComponent();
        
        _context = new CBEContext();
        
        if (speakerId > 0)
        {
            // Edit mode - load the speaker
            var speaker = _context.Speakers
                .Include(s => s.Aliases)
                .Include(s => s.SpeakerEvents)
                    .ThenInclude(se => se.Event)
                .FirstOrDefault(s => s.SpeakerId == speakerId);
            
            if (speaker != null)
            {
                _viewModel = new AddEditSpeakerViewModel(_context, speaker);
                Title = $"Edit Speaker: {speaker.Name}";
            }
            else
            {
                // Speaker not found, create new
                _viewModel = new AddEditSpeakerViewModel(_context);
                Title = "Add New Speaker";
            }
        }
        else
        {
            // Add mode
            _viewModel = new AddEditSpeakerViewModel(_context);
            Title = "Add New Speaker";
        }
        
        this.DataContext = _viewModel;
        
        // Subscribe to ViewModel events
        _viewModel.CancelRequested += () => this.Close();
        _viewModel.SaveCompleted += (success) => this.Close(success);
    }
    
    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        _context.Dispose();
    }
}