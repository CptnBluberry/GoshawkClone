using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Threading;
using CBE_Speaker_Manager.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CBE_Speaker_Manager.ViewModels;

public partial class SessionDialogViewModel : ObservableObject
{
    private readonly CBEContext _context;
    private readonly int? _eventId;
    private readonly Session? _existingSession;
    
    public static readonly string[] DefaultSessionTypes = new[]
    {
        "Keynote",
        "Lecture/Presentation",
        "Panel Discussion",
        "Workshop",
        "Break",
        "Lunch",
        "Dinner",
        "Tour/Field Trip",
        "Networking",
        "Orientation",
        "Social Event"
    };
    
    [ObservableProperty]
    private string title = string.Empty;
    
    [ObservableProperty]
    private TimeSpan? startTime;
    
    [ObservableProperty]
    private TimeSpan? endTime;
    
    [ObservableProperty]
    private string room = string.Empty;
    
    [ObservableProperty]
    private string? selectedSessionType;
    
    [ObservableProperty]
    private DateOnly? _selectedSessionDate;
    
    [ObservableProperty]
    private DateTimeOffset? _selectedSessionDatePicker;
    
    [ObservableProperty]
    private string speakerSearchText = string.Empty;
    
    public ObservableCollection<Speaker> AllSpeakers { get; } = new();
    public ObservableCollection<Speaker> FilteredSpeakers { get; } = new();
    public ObservableCollection<Speaker> SelectedSpeakers { get; } = new();
    
    public IEnumerable<string> SessionTypes => DefaultSessionTypes;
    
    // Computed property to get day of week from selected date
    public string? SelectedDayOfWeek 
    { 
        get 
        {
            if (SelectedSessionDate.HasValue)
            {
                return SelectedSessionDate.Value.ToDateTime(TimeOnly.MinValue).ToString("dddd");
            }
            return null;
        }
    }
    
    // Partial property changed handler to sync DatePicker with DateOnly
    partial void OnSelectedSessionDatePickerChanged(DateTimeOffset? value)
    {
        if (value.HasValue)
        {
            SelectedSessionDate = DateOnly.FromDateTime(value.Value.DateTime);
        }
        else
        {
            SelectedSessionDate = null;
        }
    }
    
    partial void OnSelectedSessionDateChanged(DateOnly? value)
    {
        if (value.HasValue)
        {
            SelectedSessionDatePicker = new DateTimeOffset(value.Value.ToDateTime(TimeOnly.MinValue));
        }
        else
        {
            SelectedSessionDatePicker = null;
        }
    }
    
    public SessionDialogViewModel(CBEContext context, int? eventId = null, Session? existingSession = null)
    {
        _context = context;
        _eventId = eventId;
        _existingSession = existingSession;
        
        var speakers = _context.Speakers.OrderBy(s => s.Name).ToList();
        foreach (var speaker in speakers)
        {
            AllSpeakers.Add(speaker);
        }
        
        FilteredSpeakers.AddRange(AllSpeakers);
        
        if (existingSession != null)
        {
            Title = existingSession.Title ?? string.Empty;
            StartTime = existingSession.StartTime;
            EndTime = existingSession.EndTime;
            Room = existingSession.Room ?? string.Empty;
            SelectedSessionType = existingSession.SessionType;
            SelectedSessionDate = existingSession.SessionDate;
            
            foreach (var ss in existingSession.SessionSpeakers)
            {
                SelectedSpeakers.Add(ss.Speaker);
            }
        }
        else
        {
            // Default to today for new sessions
            SelectedSessionDate = DateOnly.FromDateTime(DateTime.Today);
        }
    }
    
    partial void OnSpeakerSearchTextChanged(string value) => UpdateFilteredSpeakers();
    
    partial void OnStartTimeChanged(TimeSpan? value)
    {
        if (value.HasValue && !EndTime.HasValue)
            EndTime = value.Value.Add(TimeSpan.FromHours(1));
    }
    
    private void UpdateFilteredSpeakers()
    {
        FilteredSpeakers.Clear();
        if (string.IsNullOrWhiteSpace(SpeakerSearchText))
        {
            FilteredSpeakers.AddRange(AllSpeakers);
            return;
        }
        var filtered = AllSpeakers.Where(s =>
            s.Name.Contains(SpeakerSearchText, StringComparison.OrdinalIgnoreCase) ||
            (s.Affiliation != null && s.Affiliation.Contains(SpeakerSearchText, StringComparison.OrdinalIgnoreCase))
        ).ToList();
        FilteredSpeakers.AddRange(filtered);
    }
    
    [RelayCommand]
    private void AddSpeaker(Speaker? speaker)
    {
        if (speaker != null && !SelectedSpeakers.Contains(speaker))
        {
            SelectedSpeakers.Add(speaker);
            SpeakerSearchText = string.Empty;
        }
    }
    
    [RelayCommand]
    private void RemoveSpeaker(Speaker? speaker)
    {
        if (speaker != null)
            SelectedSpeakers.Remove(speaker);
    }
    
    [RelayCommand]
    private void Close(bool shouldSave)
    {
        if (shouldSave)
            SaveSession();
        else
            RequestClose?.Invoke(this, false);
    }
    
    public event EventHandler<bool>? RequestClose;
    
    private void SaveSession()
    {
        if (string.IsNullOrWhiteSpace(Title))
            return;
        
        if (StartTime.HasValue && EndTime.HasValue && StartTime >= EndTime)
            return;
        
        if (_existingSession != null)
        {
            _existingSession.Title = Title;
            _existingSession.StartTime = StartTime;
            _existingSession.EndTime = EndTime;
            _existingSession.Room = Room;
            _existingSession.SessionType = SelectedSessionType;
            _existingSession.SessionDate = SelectedSessionDate;
            _existingSession.DayOfWeek = SelectedDayOfWeek;
            
            _context.SessionSpeakers.RemoveRange(_existingSession.SessionSpeakers);
            
            foreach (var speaker in SelectedSpeakers)
            {
                _context.SessionSpeakers.Add(new SessionSpeaker
                {
                    SessionId = _existingSession.SessionId,
                    SpeakerId = speaker.SpeakerId,
                    Role = null
                });
            }
        }
        else
        {
            if (!_eventId.HasValue)
                return;
            
            var newSession = new Session
            {
                EventId = _eventId.Value,
                Title = Title,
                StartTime = StartTime,
                EndTime = EndTime,
                Room = Room,
                SessionType = SelectedSessionType,
                SessionDate = SelectedSessionDate,
                DayOfWeek = SelectedDayOfWeek,
                SourceFile = null
            };
            
            foreach (var speaker in SelectedSpeakers)
            {
                newSession.SessionSpeakers.Add(new SessionSpeaker
                {
                    SpeakerId = speaker.SpeakerId,
                    Role = null
                });
            }
            
            _context.Sessions.Add(newSession);
        }
        
        _context.SaveChanges();
        RequestClose?.Invoke(this, true);
    }
    
}

public static class ObservableCollectionExtensions
{
    public static void AddRange<T>(this ObservableCollection<T> collection, IEnumerable<T> items)
    {
        foreach (var item in items)
            collection.Add(item);
    }
}