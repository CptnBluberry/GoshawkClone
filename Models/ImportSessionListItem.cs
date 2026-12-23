using System;

namespace CBE_Speaker_Manager.Models;

/// <summary>
/// ViewModel for displaying import session in the Data View
/// </summary>
public class ImportSessionListItem
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string FileType { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public ImportSessionStatus Status { get; set; }
    public int SpeakerCount { get; set; }
    public int? HighConfidenceMatches { get; set; }
    public int? MediumConfidenceMatches { get; set; }
    public int? LowConfidenceMatches { get; set; }
    public int? NewSpeakers { get; set; }
    public string? ErrorMessage { get; set; }
    
    public string StatusDisplay => Status switch
    {
        ImportSessionStatus.Processing => "⏳ Processing",
        ImportSessionStatus.NeedsReview => "👁️ Needs Review",
        ImportSessionStatus.Completed => "✅ Completed",
        ImportSessionStatus.Failed => "❌ Failed",
        _ => Status.ToString()
    };
    
    public string FileSizeDisplay => FileSize switch
    {
        > 1024 * 1024 => $"{FileSize / (1024 * 1024):0.0} MB",
        > 1024 => $"{FileSize / 1024:0.0} KB",
        _ => $"{FileSize} bytes"
    };
}