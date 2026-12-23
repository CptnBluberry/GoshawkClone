using CBE_Speaker_Manager.Models;

using System;

using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CBE_Speaker_Manager.Services;

/// <summary>
/// Exports database to .db backup file and CSV files
/// </summary>
public class DatabaseExportService
{
    private readonly CBEContext _context;
    
    public DatabaseExportService(CBEContext context)
    {
        _context = context;
    }
    
    /// <summary>
    /// Exports the entire database to a .db file
    /// </summary>
    public async Task<string> ExportDatabaseFileAsync(string destinationPath)
    {
        try
        {
            var sourceDbPath = @"cbe-speaker-archive.db";
            var baseDir = AppContext.BaseDirectory;
            var sourcePath = Path.Combine(baseDir, sourceDbPath);
            
            if (!File.Exists(sourcePath))
            {
                var parentDir = Directory.GetParent(baseDir);
                while (parentDir != null)
                {
                    var testPath = Path.Combine(parentDir.FullName, sourceDbPath);
                    if (File.Exists(testPath))
                    {
                        sourcePath = testPath;
                        break;
                    }
                    parentDir = parentDir.Parent;
                }
            }
            
            if (!File.Exists(sourcePath))
            {
                throw new FileNotFoundException("Database file not found", sourcePath);
            }
            
            await Task.Run(() => File.Copy(sourcePath, destinationPath, true));
            return destinationPath;
        }
        catch (Exception ex)
        {
            throw new Exception($"Failed to export database: {ex.Message}", ex);
        }
    }
    
    /// <summary>
    /// Exports speakers, sessions, and events to CSV files
    /// </summary>
    public async Task<ExportResult> ExportToCsvAsync(string outputDirectory)
    {
        try
        {
            if (!Directory.Exists(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }
            
            var result = new ExportResult();
            
            // Export speakers
            var speakers = await _context.Speakers
                .Include(s => s.Aliases)
                .Include(s => s.SpeakerEvents)
                    .ThenInclude(se => se.Event)
                .ToListAsync();
            
            var speakersCsv = BuildSpeakersCsv(speakers);
            var speakersPath = Path.Combine(outputDirectory, "speakers.csv");
            await File.WriteAllTextAsync(speakersPath, speakersCsv, Encoding.UTF8);
            result.FilesExported++;
            result.TotalRecords += speakers.Count;
            
            // Export sessions
            var sessions = await _context.Sessions
                .Include(s => s.SessionSpeakers)
                    .ThenInclude(ss => ss.Speaker)
                .Include(s => s.Event)
                .ToListAsync();
            
            var sessionsCsv = BuildSessionsCsv(sessions);
            var sessionsPath = Path.Combine(outputDirectory, "sessions.csv");
            await File.WriteAllTextAsync(sessionsPath, sessionsCsv, Encoding.UTF8);
            result.FilesExported++;
            result.TotalRecords += sessions.Count;
            
            // Export events
            var events = await _context.Events
                .Include(e => e.SpeakerEvents)
                    .ThenInclude(se => se.Speaker)
                .Include(e => e.Sessions)
                .ToListAsync();
            
            var eventsCsv = BuildEventsCsv(events);
            var eventsPath = Path.Combine(outputDirectory, "events.csv");
            await File.WriteAllTextAsync(eventsPath, eventsCsv, Encoding.UTF8);
            result.FilesExported++;
            result.TotalRecords += events.Count;
            
            result.Success = true;
            result.OutputDirectory = outputDirectory;
            
            return result;
        }
        catch (Exception ex)
        {
            return new ExportResult { Success = false, Error = ex.Message };
        }
    }
    
    private string BuildSpeakersCsv(System.Collections.Generic.List<Speaker> speakers)
    {
        var sb = new StringBuilder();
        sb.AppendLine("SpeakerId,Name,Affiliation,Bio,AliasCount,EventCount,CreatedAt");
        
        foreach (var speaker in speakers)
        {
            sb.AppendLine($"{speaker.SpeakerId},\"{EscapeCsv(speaker.Name)}\",\"{EscapeCsv(speaker.Affiliation ?? "")}\",\"{EscapeCsv(speaker.Bio ?? "")}\",{speaker.Aliases.Count},{speaker.SpeakerEvents.Count},{speaker.CreatedAt:yyyy-MM-dd HH:mm:ss}");
        }
        
        return sb.ToString();
    }
    
    private string BuildSessionsCsv(System.Collections.Generic.List<Session> sessions)
    {
        var sb = new StringBuilder();
        sb.AppendLine("SessionId,Title,StartTime,EndTime,DayOfWeek,SessionDate,Room,SessionType,EventName,SpeakerCount");
        
        foreach (var session in sessions)
        {
            var startTime = session.StartTime.HasValue ? session.StartTime.Value.ToString(@"hh\:mm\:ss") : "";
            var endTime = session.EndTime.HasValue ? session.EndTime.Value.ToString(@"hh\:mm\:ss") : "";
            var sessionDate = session.SessionDate.HasValue ? session.SessionDate.Value.ToString("yyyy-MM-dd") : "";
            var eventName = session.Event != null ? $"{EscapeCsv(session.Event.ProgramName ?? "")} {session.Event.Year}" : "";
            
            sb.AppendLine($"{session.SessionId},\"{EscapeCsv(session.Title)}\",{startTime},{endTime},\"{EscapeCsv(session.DayOfWeek ?? "")}\",{sessionDate},\"{EscapeCsv(session.Room ?? "")}\",\"{EscapeCsv(session.SessionType ?? "")}\",\"{EscapeCsv(eventName)}\",{session.SessionSpeakers.Count}");
        }
        
        return sb.ToString();
    }
    
    private string BuildEventsCsv(System.Collections.Generic.List<Event> events)
    {
        var sb = new StringBuilder();
        sb.AppendLine("EventId,ProgramName,Year,StartDate,EndDate,Location,SessionCount,SpeakerCount");
        
        foreach (var evt in events)
        {
            var startDate = evt.StartDate.HasValue ? evt.StartDate.Value.ToString("yyyy-MM-dd") : "";
            var endDate = evt.EndDate.HasValue ? evt.EndDate.Value.ToString("yyyy-MM-dd") : "";
            
            sb.AppendLine($"{evt.EventId},\"{EscapeCsv(evt.ProgramName)}\",{evt.Year},{startDate},{endDate},\"{EscapeCsv(evt.Location ?? "")}\",{evt.Sessions.Count},{evt.SpeakerEvents.Count}");
        }
        
        return sb.ToString();
    }
    
    private string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        return value.Replace("\"", "\"\"");
    }
}

public class ExportResult
{
    public bool Success { get; set; }
    public int FilesExported { get; set; }
    public int TotalRecords { get; set; }
    public string? OutputDirectory { get; set; }
    public string? Error { get; set; }
}