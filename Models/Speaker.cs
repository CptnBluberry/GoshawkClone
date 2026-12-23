using System;
using System.Collections.Generic;

namespace CBE_Speaker_Manager.Models;

/// <summary>
/// Represents a speaker in the system
/// </summary>
public class Speaker
{
    public int SpeakerId { get; set; }
    
    /// <summary>
    /// Canonical name of the speaker (e.g., "Richard Moore")
    /// </summary>
    public required string Name { get; set; }
    
    /// <summary>
    /// Current or most recent affiliation/organization
    /// </summary>
    public string? Affiliation { get; set; }
    
    /// <summary>
    /// Biography or additional notes about the speaker
    /// </summary>
    public string? Bio { get; set; }
    
    /// <summary>
    /// Additional notes about the speaker (legacy field, kept for compatibility)
    /// </summary>
    public string? Notes { get; set; }
    
    /// <summary>
    /// Date this speaker record was created
    /// </summary>
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    
    /// <summary>
    /// Date this speaker record was created (alias for CreatedDate)
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Date this speaker record was last updated
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Navigation property for name aliases (e.g., "Dick Moore", "R. Moore")
    /// </summary>
    public virtual ICollection<SpeakerAlias> Aliases { get; set; } = new List<SpeakerAlias>();
    
    /// <summary>
    /// Navigation property for speaker events
    /// </summary>
    public virtual ICollection<SpeakerEvent> SpeakerEvents { get; set; } = new List<SpeakerEvent>();
}

/// <summary>
/// Represents a name variant for a speaker
/// </summary>
public class SpeakerAlias
{
    public int AliasId { get; set; }
    
    public int SpeakerId { get; set; }
    public virtual Speaker Speaker { get; set; } = null!;
    
    /// <summary>
    /// Alternative name variant (e.g., "Dick Moore", "Dr. R. Moore")
    /// </summary>
    public required string AliasName { get; set; }
    
    /// <summary>
    /// Source file where this alias was found
    /// </summary>
    public string? SourceFile { get; set; }
    
    /// <summary>
    /// Date this alias was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Junction table linking speakers to events (handles title/org changes per event)
/// </summary>
public class SpeakerEvent
{
    public int SpeakerId { get; set; }
    public virtual Speaker Speaker { get; set; } = null!;
    
    public int EventId { get; set; }
    public virtual Event Event { get; set; } = null!;
    
    /// <summary>
    /// Speaker's title at this specific event (e.g., "VP of Operations")
    /// </summary>
    public string? TitleAtEvent { get; set; }
    
    /// <summary>
    /// Speaker's organization at this specific event
    /// </summary>
    public string? AffiliationAtEvent { get; set; }
    
    /// <summary>
    /// Event-specific notes for this speaker
    /// </summary>
    public string? Notes { get; set; }
}
