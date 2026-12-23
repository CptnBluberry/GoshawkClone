using System;
using System.Collections.Generic;

namespace CBE_Speaker_Manager.Models;

/// <summary>
/// Represents an import session - a document upload and its processing
/// </summary>
public class ImportSession
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string FileType { get; set; } = string.Empty;
    public ImportSessionStatus Status { get; set; }
    public string? ErrorMessage { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    // Navigation properties
    public ImportDocument? Document { get; set; }
    public List<ImportSpeaker> ImportSpeakers { get; set; } = new();
    public List<ImportLog> Logs { get; set; } = new();
}
