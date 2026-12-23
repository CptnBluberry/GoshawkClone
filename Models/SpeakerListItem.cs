using System;

namespace CBE_Speaker_Manager.Models;

/// <summary>
/// ViewModel for displaying speaker in the Data View
/// </summary>
public class SpeakerListItem
{
    public int SpeakerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Affiliation { get; set; }
    public string? Bio { get; set; }
    public int AliasCount { get; set; }
    public int EventCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    
    public string DisplayAffiliation => Affiliation ?? "N/A";
    public string DisplayEvents => EventCount == 0 ? "No events" : $"{EventCount} event{(EventCount != 1 ? "s" : "")}";
    public string DisplayAliases => AliasCount == 0 ? "None" : $"{AliasCount} alias{(AliasCount != 1 ? "es" : "")}";
    
    public string FullName => $"{Name} ({DisplayAffiliation})";
}