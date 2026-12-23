using System;
using System.Collections.Generic;

namespace CBE_Speaker_Manager.Models;

/// <summary>
/// Represents a session within an event
/// </summary>
public class Session
{
    public int SessionId { get; set; }
    
    public int EventId { get; set; }
    public virtual Event Event { get; set; } = null!;
    
    /// <summary>
    /// Session title (e.g., "Keynote: The Future of Energy")
    /// </summary>
    public string? Title { get; set; }
    
    /// <summary>
    /// Start time (e.g., 8:00 AM)
    /// </summary>
    public TimeSpan? StartTime { get; set; }
    
    /// <summary>
    /// End time (e.g., 8:45 AM)
    /// </summary>
    public TimeSpan? EndTime { get; set; }
    
    /// <summary>
    /// Room or location for this session (e.g., "Conference Room A", "Main Hall")
    /// </summary>
    public string? Room { get; set; }
    
    /// <summary>
    /// Day of the week (e.g., "Monday", "Tuesday") - auto-calculated from SessionDate
    /// </summary>
    public string? DayOfWeek { get; set; }
    
    /// <summary>
    /// The actual calendar date for this session
    /// </summary>
    public DateOnly? SessionDate { get; set; }
    
    /// <summary>
    /// Session type (e.g., "Keynote", "Panel", "Breakout", "Workshop")
    /// </summary>
    public string? SessionType { get; set; }
    
    /// <summary>
    /// Raw time string from source (preserves original formatting)
    /// </summary>
    public string? RawTimeString { get; set; }
    
    /// <summary>
    /// Whether this session was cancelled/not-attended
    /// </summary>
    public bool IsCancelled { get; set; } = false;
    
    /// <summary>
    /// Source file this session was imported from
    /// </summary>
    public string? SourceFile { get; set; }
    
    /// <summary>
    /// Navigation property for speakers in this session
    /// </summary>
    public virtual ICollection<SessionSpeaker> SessionSpeakers { get; set; } = new List<SessionSpeaker>();
}

/// <summary>
/// Junction table linking sessions to speakers (a session can have multiple speakers)
/// </summary>
public class SessionSpeaker
{
    public int SessionId { get; set; }
    public virtual Session Session { get; set; } = null!;
    
    public int SpeakerId { get; set; }
    public virtual Speaker Speaker { get; set; } = null!;
    
    /// <summary>
    /// Speaker's role in this session (e.g., "Moderator", "Panelist", "Keynote Speaker")
    /// </summary>
    public string? Role { get; set; }
}