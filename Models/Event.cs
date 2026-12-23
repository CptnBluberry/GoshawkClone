using System;
using System.Collections.Generic;

namespace CBE_Speaker_Manager.Models;

/// <summary>
/// Represents a CBE program (EEC, Summit, or LEHI)
/// </summary>
public class Event
{
    public int EventId { get; set; }
    
    /// <summary>
    /// Program name: "Energy Executive Course", "Energy Executive Summit", "Legislative Energy Horizon Institute"
    /// </summary>
    public required string ProgramName { get; set; }
    
    /// <summary>
    /// Year of the event (e.g., 2016, 2025)
    /// </summary>
    public int Year { get; set; }
    
    /// <summary>
    /// Start date of the event
    /// </summary>
    public DateOnly? StartDate { get; set; }
    
    /// <summary>
    /// End date of the event
    /// </summary>
    public DateOnly? EndDate { get; set; }
    
    /// <summary>
    /// Location (e.g., "Moscow, ID", "Austin, TX")
    /// </summary>
    public string? Location { get; set; }
    
    /// <summary>
    /// Source filename this event was imported from
    /// </summary>
    public string? SourceFile { get; set; }
    
    /// <summary>
    /// Navigation property for sessions
    /// </summary>
    public virtual ICollection<Session> Sessions { get; set; } = new List<Session>();
    
    /// <summary>
    /// Navigation property for speaker registrations
    /// </summary>
    public virtual ICollection<SpeakerEvent> SpeakerEvents { get; set; } = new List<SpeakerEvent>();
}