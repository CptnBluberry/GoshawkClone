using System;

namespace CBE_Speaker_Manager.Models;

/// <summary>
/// Represents a data quality issue detected in the database
/// </summary>
public class DataQualityIssue
{
    public int IssueId { get; set; }
    public IssueType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public int? RecordId { get; set; }
    public string? RelatedRecordType { get; set; }
    public DateTime DetectedAt { get; set; }
    public bool IsResolved { get; set; }
    public string? FixSuggestion { get; set; }
}

public enum IssueType
{
    OrphanedSpeaker,        // Speaker with no events
    MissingAffiliation,     // Speaker with null/empty affiliation
    MissingBio,            // Speaker with null/empty bio (optional)
    DuplicateCandidate,    // Potential duplicate based on name similarity
    SessionNoSpeakers,     // Session with no speakers assigned
    EventNoSessions,       // Event with no sessions
    EmptyAlias,            // Speaker with empty alias
    UnlinkedSession,       // Session not linked to any event
    SensitiveData,         // Contains phone numbers, emails, etc.
    GenericIssue           // Other issues
}