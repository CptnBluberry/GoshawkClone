using System;
using System.Collections.Generic;

namespace CBE_Speaker_Manager.Models;

/// <summary>
/// Summary of import preview for UI display
/// </summary>
public class ImportPreview
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public DateTime CreatedAt { get; set; }

    // Summary counts
    public int TotalSpeakers { get; set; }
    public int HighConfidenceMatches { get; set; }
    public int MediumConfidenceMatches { get; set; }
    public int LowConfidenceMatches { get; set; }
    public int NewSpeakers { get; set; }
    public int SensitiveDataDetected { get; set; }
    public int LogisticsLinesFiltered { get; set; }

    // Individual speaker previews
    public List<ImportSpeakerPreview> SpeakerPreviews { get; set; } = new();
}

/// <summary>
/// Preview data for a single speaker during import review
/// </summary>
public class ImportSpeakerPreview
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ImportSpeakerId { get; set; }
    public Guid SessionId { get; set; }

    // Imported data
    public string? Name { get; set; }
    public string? Affiliation { get; set; }
    public string? Bio { get; set; }

    // Duplicate detection results
    public ConfidenceLevel ConfidenceLevel { get; set; }
    public double ConfidenceScore { get; set; }
    public MatchReason? MatchReason { get; set; }
    public string? Explanation { get; set; }

    // Existing speaker if match found
    public int? ExistingSpeakerId { get; set; }
    public string? ExistingSpeakerName { get; set; }
    public string? ExistingSpeakerAffiliation { get; set; }

    // Suggestions
    public string? SuggestedName { get; set; }

    // Flags
    public bool HasSensitiveData { get; set; }
    public string? SensitiveDataType { get; set; }
    public bool IsLogisticsLine { get; set; }

    // User decision (set during review)
    public SpeakerAction? UserAction { get; set; }
    public Guid? TargetSpeakerId { get; set; } // For merge/update operations
}

