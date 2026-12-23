using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using CBE_Speaker_Manager.Models;

namespace CBE_Speaker_Manager.Services.Import;

/// <summary>
/// Advanced speaker line parser with support for multiple formats, titles, and multi-line bios
/// </summary>
public static class SpeakerParser
{
    private static readonly string[] Titles = { "Dr.", "Rev.", "Mr.", "Ms.", "Prof.", "Sr.", "Bro.", "Pastor", "Bishop", "Rabbi", "Fr." };
    
    /// <summary>
    /// Parses speaker information from raw text with advanced pattern matching
    /// </summary>
    public static List<ImportSpeaker> Parse(string text, Guid sessionId)
    {
        var speakers = new List<ImportSpeaker>();
        var lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        var cleanLines = CleanTextLines(lines);
        int order = 0;

        // Try advanced parsing first
        var advancedSpeakers = ParseWithAdvancedLogic(cleanLines, sessionId, ref order);
        if (advancedSpeakers.Count > 0)
        {
            speakers.AddRange(advancedSpeakers);
        }
        else
        {
            // Fallback to simple line-by-line parsing
            foreach (var line in cleanLines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                var parsedLine = ParseSpeakerLine(line, sessionId, order++);
                if (parsedLine != null)
                {
                    speakers.Add(parsedLine);
                }
            }
        }

        return speakers;
    }

    /// <summary>
    /// Cleans and preprocesses text lines before parsing
    /// </summary>
    private static string[] CleanTextLines(string[] lines)
    {
        var cleaned = new List<string>();
        var bioBuffer = new StringBuilder();
        var currentSpeakerLine = "";

        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                if (!string.IsNullOrEmpty(currentSpeakerLine) && bioBuffer.Length > 0)
                {
                    currentSpeakerLine += " " + bioBuffer.ToString().Trim();
                    cleaned.Add(currentSpeakerLine);
                    currentSpeakerLine = "";
                    bioBuffer.Clear();
                }
                continue;
            }

            if (IsLikelySpeakerLine(trimmed))
            {
                if (!string.IsNullOrEmpty(currentSpeakerLine))
                {
                    if (bioBuffer.Length > 0)
                    {
                        currentSpeakerLine += " " + bioBuffer.ToString().Trim();
                    }
                    cleaned.Add(currentSpeakerLine);
                }
                
                currentSpeakerLine = trimmed;
                bioBuffer.Clear();
            }
            else
            {
                if (!string.IsNullOrEmpty(currentSpeakerLine))
                {
                    bioBuffer.AppendLine(trimmed);
                }
                else
                {
                    cleaned.Add(trimmed);
                }
            }
        }

        if (!string.IsNullOrEmpty(currentSpeakerLine))
        {
            if (bioBuffer.Length > 0)
            {
                currentSpeakerLine += " " + bioBuffer.ToString().Trim();
            }
            cleaned.Add(currentSpeakerLine);
        }

        return cleaned.ToArray();
    }

    /// <summary>
    /// Determines if a line looks like it starts with a speaker name
    /// </summary>
    private static bool IsLikelySpeakerLine(string line)
    {
        if (line.StartsWith("-") || line.StartsWith("*") || line.StartsWith("•"))
            return false;
        
        if (line.StartsWith("Copyright") || line.StartsWith("©"))
            return false;
            
        if (char.IsUpper(line, 0))
            return true;
            
        return Titles.Any(t => line.StartsWith(t, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Advanced parsing with regex patterns for common formats
    /// </summary>
    private static List<ImportSpeaker> ParseWithAdvancedLogic(string[] lines, Guid sessionId, ref int order)
    {
        var speakers = new List<ImportSpeaker>();
        
        // Pattern 1: "Title Name - Affiliation: Bio"
        var dashPattern = new Regex(@"^(Dr\.|Rev\.|Mr\.|Ms\.|Prof\.|Sr\.|Pastor\s|\b)?\s*([A-Z][a-zA-Z]+(?:\s+[A-Z][a-zA-Z]+)*)\s*[-–—]\s*(.+?)(?:\s*:\s*(.+))?$", RegexOptions.Compiled);
        
        // Pattern 2: "Name, Affiliation (Bio)"
        var parenPattern = new Regex(@"^([A-Z][a-zA-Z]+(?:\s+[A-Z][a-zA-Z]+)*(?:\s+[a-z]+)?)\s*,\s*(.+?)\s*\((.+)\)$", RegexOptions.Compiled);
        
        // Pattern 3: "Title Name (Affiliation) - Bio"
        var titleParenPattern = new Regex(@"^(Dr\.|Rev\.|Mr\.|Ms\.|Prof\.|Sr\.|Pastor\s)?\s*([A-Z][a-zA-Z]+(?:\s+[A-Z][a-zA-Z]+)*)\s*\(([^)]+)\)\s*[-–—]?\s*(.+)?$", RegexOptions.Compiled);

        // Pattern 4: "Name1, Name2, Moderator: Name3" (multiple speakers on one line)
        var multipleSpeakersPattern = new Regex(@"^([A-Z][a-zA-Z]+(?:\s+[A-Z][a-zA-Z]+)+)(?:,\s*([A-Z][a-zA-Z]+(?:\s+[A-Z][a-zA-Z]+)+))*(?:,\s*Moderator:\s*([A-Z][a-zA-Z]+(?:\s+[A-Z][a-zA-Z]+)+))?$", RegexOptions.Compiled);

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            ImportSpeaker? speaker = null;

            // Check if this line looks like a session title followed by speakers
            // Session title pattern: Line with no commas, followed by a line with commas and/or "Moderator:"
            if (i + 1 < lines.Length && 
                !line.Contains(',') && 
                !line.Contains(':') &&
                lines[i + 1].Contains(','))
            {
                // This is likely a session title, skip it
                // The next line with commas will be parsed as speakers
                continue;
            }

            // Pattern 4: Multiple speakers on one line
            if (multipleSpeakersPattern.IsMatch(line) || line.Contains("Moderator:"))
            {
                var speakersInLine = ParseMultipleSpeakers(line, sessionId, ref order);
                speakers.AddRange(speakersInLine);
                continue;
            }

            if (dashPattern.IsMatch(line))
            {
                var match = dashPattern.Match(line);
                var title = match.Groups[1].Success ? match.Groups[1].Value.Trim() : "";
                var name = match.Groups[2].Value.Trim();
                var affiliation = match.Groups[3].Value.Trim();
                var bio = match.Groups[4].Success ? match.Groups[4].Value.Trim() : "";

                speaker = new ImportSpeaker
                {
                    SessionId = sessionId,
                    Title = string.IsNullOrWhiteSpace(title) ? null : title,
                    Name = name,
                    Affiliation = string.IsNullOrWhiteSpace(affiliation) ? null : affiliation,
                    Bio = string.IsNullOrWhiteSpace(bio) ? null : bio,
                    Order = order++
                };
            }
            else if (parenPattern.IsMatch(line))
            {
                var match = parenPattern.Match(line);
                var name = match.Groups[1].Value.Trim();
                var affiliation = match.Groups[2].Value.Trim();
                var bio = match.Groups[3].Value.Trim();

                speaker = new ImportSpeaker
                {
                    SessionId = sessionId,
                    Name = name,
                    Affiliation = string.IsNullOrWhiteSpace(affiliation) ? null : affiliation,
                    Bio = string.IsNullOrWhiteSpace(bio) ? null : bio,
                    Order = order++
                };
            }
            else if (titleParenPattern.IsMatch(line))
            {
                var match = titleParenPattern.Match(line);
                var title = match.Groups[1].Success ? match.Groups[1].Value.Trim() : "";
                var name = match.Groups[2].Value.Trim();
                var affiliation = match.Groups[3].Value.Trim();
                var bio = match.Groups[4].Success ? match.Groups[4].Value.Trim() : "";

                speaker = new ImportSpeaker
                {
                    SessionId = sessionId,
                    Title = string.IsNullOrWhiteSpace(title) ? null : title,
                    Name = name,
                    Affiliation = string.IsNullOrWhiteSpace(affiliation) ? null : affiliation,
                    Bio = string.IsNullOrWhiteSpace(bio) ? null : bio,
                    Order = order++
                };
            }

            if (speaker != null)
            {
                speakers.Add(speaker);
            }
        }

        return speakers;
    }

    /// <summary>
    /// Parses multiple speakers from a single line (e.g., "John Doe, Jane Smith, Moderator: Bob Johnson")
    /// </summary>
    private static List<ImportSpeaker> ParseMultipleSpeakers(string line, Guid sessionId, ref int order)
    {
        var speakers = new List<ImportSpeaker>();
        
        // Split by comma but preserve "Moderator:" as part of the name
        var parts = line.Split(',').Select(p => p.Trim()).ToList();
        
        foreach (var part in parts)
        {
            if (string.IsNullOrWhiteSpace(part)) continue;
            
            var name = part;
            var title = string.Empty;
            
            // Handle "Moderator: Name" format
            if (name.StartsWith("Moderator:", StringComparison.OrdinalIgnoreCase))
            {
                name = name.Substring(10).Trim();
            }
            
            // Extract title if present
            foreach (var t in Titles)
            {
                if (name.StartsWith(t, StringComparison.OrdinalIgnoreCase))
                {
                    title = t;
                    name = name.Substring(t.Length).TrimStart();
                    break;
                }
            }
            
            // Skip if it looks like a time range or logistics info
            if (name.Contains(':') || 
                name.StartsWith("8:") || 
                name.StartsWith("10:") || 
                name.StartsWith("12:") ||
                name.StartsWith("Terrace") ||
                name.StartsWith("Bus ") ||
                name.StartsWith("Wi-Fi") ||
                name.StartsWith("Copyright"))
            {
                continue;
            }
            
            // Only add if it looks like a person's name (has at least first and last name)
            var nameParts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (nameParts.Length >= 2 && 
                nameParts.All(n => n.Length > 1 && char.IsLetter(n[0])))
            {
                speakers.Add(new ImportSpeaker
                {
                    SessionId = sessionId,
                    Title = string.IsNullOrWhiteSpace(title) ? null : title,
                    Name = name,
                    Affiliation = null,
                    Bio = null,
                    Order = order++
                });
            }
        }
        
        return speakers;
    }

    /// <summary>
    /// Legacy simple line parsing (fallback)
    /// </summary>
    private static ImportSpeaker? ParseSpeakerLine(string line, Guid sessionId, int order)
    {
        var name = line;
        var affiliation = string.Empty;
        var bio = string.Empty;
        var title = string.Empty;

        // Extract title first
        foreach (var t in Titles)
        {
            if (line.StartsWith(t, StringComparison.OrdinalIgnoreCase))
            {
                title = t;
                line = line.Substring(t.Length).TrimStart();
                break;
            }
        }

        var parenIndex = line.IndexOf('(');
        if (parenIndex > 0)
        {
            name = line.Substring(0, parenIndex).Trim();
            var rest = line.Substring(parenIndex);

            var closeParenIndex = rest.IndexOf(')');
            if (closeParenIndex > 0)
            {
                affiliation = rest.Substring(1, closeParenIndex - 1).Trim();
                if (closeParenIndex < rest.Length - 1)
                {
                    bio = rest.Substring(closeParenIndex + 1).Trim();
                }
            }
            else
            {
                bio = rest.Substring(1).Trim();
            }
        }
        else
        {
            var commaIndex = line.IndexOf(',');
            if (commaIndex > 0)
            {
                affiliation = line.Substring(commaIndex + 1).Trim();
                name = line.Substring(0, commaIndex).Trim();
            }
            
            // Check for dash separator
            var dashIndex = line.IndexOf('-');
            if (dashIndex > 0 && string.IsNullOrEmpty(affiliation))
            {
                name = line.Substring(0, dashIndex).Trim();
                var afterDash = line.Substring(dashIndex + 1).Trim();
                
                var colonIndex = afterDash.IndexOf(':');
                if (colonIndex > 0)
                {
                    affiliation = afterDash.Substring(0, colonIndex).Trim();
                    bio = afterDash.Substring(colonIndex + 1).Trim();
                }
                else
                {
                    bio = afterDash;
                }
            }
        }

        if (string.IsNullOrWhiteSpace(name)) return null;

        return new ImportSpeaker
        {
            SessionId = sessionId,
            Title = string.IsNullOrWhiteSpace(title) ? null : title,
            Name = name,
            Affiliation = string.IsNullOrWhiteSpace(affiliation) ? null : affiliation,
            Bio = string.IsNullOrWhiteSpace(bio) ? null : bio,
            Order = order
        };
    }
}