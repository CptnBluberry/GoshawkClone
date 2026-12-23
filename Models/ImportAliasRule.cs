namespace CBE_Speaker_Manager.Models;

/// <summary>
/// Represents a batch alias rule created during import
/// "Always treat Bob Moore as Robert Moore for this import"
/// </summary>
public class ImportAliasRule
{
    public string NewNamePattern { get; set; } = string.Empty;
    public int ExistingSpeakerId { get; set; }
    public string ExistingSpeakerName { get; set; } = string.Empty;
    public bool ApplyToRestOfImport { get; set; } = true;
    public bool CreateAlias { get; set; } = true;
    public string AliasType { get; set; } = "nickname"; // nickname, variant, typo
    public string Reason { get; set; } = string.Empty;
}