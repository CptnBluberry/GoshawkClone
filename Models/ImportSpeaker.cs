using System;

namespace CBE_Speaker_Manager.Models;

/// <summary>
/// Confidence level for duplicate/speaker matching
/// </summary>
public enum ConfidenceLevel
{
    None,      // No match found
    High,      // Auto-merge suggestion (user confirms)
    Medium,    // Requires side-by-side review
    Low        // Possible duplicate, optional review
}

/// <summary>
/// Reason for a duplicate match
/// </summary>
public enum MatchReason
{
    ExactName,
    NicknameMatch,
    SameOrgOnly,
    FuzzyName,
    CombinedFactors,
    SensitiveData
}

/// <summary>
/// Actions a user can take on a speaker during review
/// </summary>
public enum SpeakerAction
{
    Import,    // Create as new speaker
    Update,    // Update existing speaker
    Merge,     // Merge with existing (add as alias)
    Skip       // Dont import
}

/// <summary>
/// Status of an import session
/// </summary>
public enum ImportSessionStatus
{
    Processing,
    NeedsReview,
    Completed,
    Failed
}

/// <summary>
/// Type of import event
/// </summary>
public enum ImportEventType
{
    Info,
    Warning,
    Error
}

/// <summary>
/// Represents a parsed speaker before import to database
/// </summary>
public class ImportSpeaker
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Affiliation { get; set; }
    public string? Title { get; set; }
    public string? Bio { get; set; }
    public string SourceLine { get; set; } = string.Empty;
    public int Order { get; set; }
    public bool IsSelected { get; set; } = true;
    public Guid? ExistingSpeakerId { get; set; } // If duplicate found in database
    public string? ExistingSpeakerName { get; set; }
    public ConfidenceLevel ConfidenceLevel { get; set; }
    public MatchReason MatchReason { get; set; }
    public double ConfidenceScore { get; set; }
    public string? ConflictExplanation { get; set; } // "Nickname match + same organization"
    public bool IsSensitiveData { get; set; } // Phone number, Wi-Fi password, etc.
    public string? SensitiveDataType { get; set; } // "PhoneNumber", "WifiPassword"
    public ImportSpeakerPreview? ImportSpeakerPreview { get; set; }
}
