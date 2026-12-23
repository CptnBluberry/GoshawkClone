using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CBE_Speaker_Manager.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CBE_Speaker_Manager.ViewModels;

public partial class SessionGridViewModel : ObservableObject
{
    private readonly Session _session;
    
    [ObservableProperty]
    private string _title = string.Empty;
    
    [ObservableProperty]
    private string _sessionType = string.Empty;
    
    [ObservableProperty]
    private string _room = string.Empty;
    
    [ObservableProperty]
    private string _speakersDisplay = string.Empty;
    
    // For grid positioning
    public int SessionId => _session.SessionId;
    public TimeSpan? StartTime => _session.StartTime;
    public TimeSpan? EndTime => _session.EndTime;
    public string? DayOfWeek => _session.DayOfWeek;
    public DateOnly? SessionDate => _session.SessionDate;
    
    // Display properties for the calendar UI
    public string TimeDisplay => FormatTimeDisplay(StartTime, EndTime);
    
    // Computed properties for grid layout
    public int StartHour => StartTime?.Hours ?? 0;
    public int StartMinute => StartTime?.Minutes ?? 0;
    public int EndHour => EndTime?.Hours ?? 0;
    public int EndMinute => EndTime?.Minutes ?? 0;
    
    // Duration in minutes
    public int DurationMinutes => CalculateDurationMinutes();
    
    // Vertical position in pixels (1 pixel per minute)
    public double TopPosition => CalculateTopPosition();
    
    // Height in pixels
    public double Height => CalculateHeight();
    
    public SessionGridViewModel(Session session)
    {
        _session = session;
        Title = session.Title ?? string.Empty;
        SessionType = session.SessionType ?? string.Empty;
        Room = session.Room ?? string.Empty;
        
        if (_session.SessionSpeakers != null && _session.SessionSpeakers.Any())
        {
            SpeakersDisplay = string.Join(", ", _session.SessionSpeakers.Select(ss => ss.Speaker.Name));
        }
        else
        {
            SpeakersDisplay = "No speakers";
        }
    }
    
    private int CalculateDurationMinutes()
    {
        if (StartTime.HasValue && EndTime.HasValue)
        {
            var start = StartTime.Value;
            var end = EndTime.Value;
            return (int)(end - start).TotalMinutes;
        }
        return 60; // Default 1 hour
    }
    
    private double CalculateTopPosition()
    {
        if (!StartTime.HasValue) return 0;
        
        // 1 pixel per minute from midnight
        var hours = StartTime.Value.Hours;
        var minutes = StartTime.Value.Minutes;
        return (hours * 60) + minutes;
    }
    
    private double CalculateHeight()
    {
        // 1 pixel per minute
        return DurationMinutes;
    }
    
    internal static string FormatTimeDisplay(TimeSpan? startTime, TimeSpan? endTime)
    {
        if (startTime is not TimeSpan start) return "TBD";

        var startText = DateTime.Today.Add(start).ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture);
        if (endTime is not TimeSpan end) return startText;

        var endText = DateTime.Today.Add(end).ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture);
        return $"{startText} - {endText}";
    }
}
