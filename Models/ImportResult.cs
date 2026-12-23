using System;
using System.Collections.Generic;

namespace CBE_Speaker_Manager.Models;

/// <summary>
/// Result of committing an import session
/// </summary>
public class ImportResult
{
    public Guid SessionId { get; set; }
    public int SpeakersImported { get; set; }
    public int SpeakersUpdated { get; set; }
    public int SpeakersSkipped { get; set; }
    public List<string> Errors { get; set; } = new();
}
