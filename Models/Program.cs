namespace CBE_Speaker_Manager.Models;

/// <summary>
/// Represents a CBE program (EEC, Summit, LEHI, etc.)
/// </summary>
public class CbeProgram
{
    public int ProgramId { get; set; }
    
    /// <summary>
    /// Program name (e.g., "Energy Executive Course")
    /// </summary>
    public required string Name { get; set; }
    
    /// <summary>
    /// Whether this program is active (can be selected for new events)
    /// </summary>
    public bool IsActive { get; set; } = true;
}
