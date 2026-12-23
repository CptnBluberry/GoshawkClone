using System;

namespace CBE_Speaker_Manager.Models;

/// <summary>
/// Represents an import operation log entry
/// Stored in database for export/import history tracking
/// </summary>
public class ImportLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public ImportEventType EventType { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
