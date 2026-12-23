using System;

namespace CBE_Speaker_Manager.Models;

/// <summary>
/// Represents a source document (Word or PDF) selected for import
/// </summary>
public class ImportDocument
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Author { get; set; }
    public int? PageCount { get; set; }
    public string? ExtractedText { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation property
    public ImportSession? ImportSession { get; set; }
}
