using System;

using System;

namespace CBE_Speaker_Manager.Models;

/// <summary>
/// ViewModel for displaying session in the Data View
/// </summary>
public class SessionListItem
{
    public int SessionId { get; set; }
    public string Title { get; set; } = string.Empty;
    public TimeSpan? StartTime { get; set; }
    public TimeSpan? EndTime { get; set; }
    public string? DayOfWeek { get; set; }
    public DateOnly? SessionDate { get; set; }
    public string? Room { get; set; }
    public string? SessionType { get; set; }
    public string EventName { get; set; } = string.Empty;
    public int SpeakerCount { get; set; }
    
    public string TimeDisplay => FormatTimeDisplay(StartTime, EndTime);
    public string SpeakerDisplay => SpeakerCount == 0 ? "No speakers" : $"{SpeakerCount} speaker{(SpeakerCount != 1 ? "s" : "")}";
    public string DateDisplay => SessionDate.HasValue ? SessionDate.Value.ToString("MMM d, yyyy") : (DayOfWeek ?? "TBD");
    
    public static string FormatTimeDisplay(TimeSpan? start, TimeSpan? end)
    {
        if (start.HasValue && end.HasValue)
        {
            return $"{FormatTime(start.Value)} - {FormatTime(end.Value)}";
        }
        if (start.HasValue)
        {
            return FormatTime(start.Value);
        }
        return "TBD";
    }
    
    private static string FormatTime(TimeSpan time)
    {
        int hour = time.Hours;
        int minute = time.Minutes;
        string period = hour >= 12 ? "PM" : "AM";
        hour = hour > 12 ? hour - 12 : (hour == 0 ? 12 : hour);
        return $"{hour}:{minute:D2} {period}";
    }
}