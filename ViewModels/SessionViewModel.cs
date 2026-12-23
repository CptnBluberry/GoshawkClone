using System;
using System.Linq;
using CBE_Speaker_Manager.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CBE_Speaker_Manager.ViewModels;

public partial class SessionViewModel : ObservableObject
{
    private readonly Session _session;
    
    public int SessionId => _session.SessionId;
    public int EventId => _session.EventId;
    
    [ObservableProperty]
    private string title = string.Empty;
    
    [ObservableProperty]
    private TimeSpan? startTime;
    
    [ObservableProperty]
    private TimeSpan? endTime;
    
    [ObservableProperty]
    private string room = string.Empty;
    
    [ObservableProperty]
    private string? sessionType;
    
    public string TimeDisplay => FormatTimeDisplay();
    public string SpeakersDisplay => GetSpeakersDisplay();
    public string RoomDisplay => string.IsNullOrEmpty(Room) ? "No room" : Room;
    
    // Events for Edit and Delete commands - no longer used, commands are on parent EventViewModel
    // Kept for backward compatibility but should not be used
    [Obsolete("Edit/Delete are now handled via EventViewModel.EditSessionCommand and DeleteSessionCommand")]
    public event Action? EditRequested;
    [Obsolete("Edit/Delete are now handled via EventViewModel.EditSessionCommand and DeleteSessionCommand")]
    public event Action? DeleteRequested;
    
    [RelayCommand]
    private void MoveUp()
    {
        // TODO: Implement move up logic
    }
    
    [RelayCommand]
    private void MoveDown()
    {
        // TODO: Implement move down logic
    }
    
    // Edit and Delete commands removed - use EventViewModel.EditSessionCommand and DeleteSessionCommand instead
    
    public SessionViewModel(Session session)
    {
        _session = session;
        Title = session.Title ?? string.Empty;
        StartTime = session.StartTime;
        EndTime = session.EndTime;
        Room = session.Room ?? string.Empty;
        SessionType = session.SessionType;
    }
    
    private string FormatTimeDisplay()
    {
        if (StartTime is not TimeSpan start) return "TBD";

        var startText = DateTime.Today.Add(start).ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture);
        return startText;
    }
    
    private string GetSpeakersDisplay()
    {
        if (_session.SessionSpeakers == null || !_session.SessionSpeakers.Any())
            return "No speakers";
        
        return string.Join(", ", _session.SessionSpeakers.Select(ss => ss.Speaker.Name));
    }
    
    public void UpdateFromSession()
    {
        Title = _session.Title ?? string.Empty;
        StartTime = _session.StartTime;
        EndTime = _session.EndTime;
        Room = _session.Room ?? string.Empty;
        SessionType = _session.SessionType;
    }
}