using CBE_Speaker_Manager.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace CBE_Speaker_Manager.Services;

/// <summary>
/// Imports/restores database from .db backup file
/// </summary>
public class DatabaseImportService
{
    private readonly CBEContext _context;
    
    public DatabaseImportService(CBEContext context)
    {
        _context = context;
    }
    
    /// <summary>
    /// Imports database from a .db file (replaces current database)
    /// </summary>
    public async Task<DatabaseImportResult> ImportDatabaseFileAsync(string sourcePath, bool createBackup = true)
    {
        try
        {
            if (!File.Exists(sourcePath))
            {
                return new DatabaseImportResult 
                { 
                    Success = false, 
                    Error = $"Source file not found: {sourcePath}" 
                };
            }
            
            // Validate it's a SQLite database
            if (!IsValidSqliteFile(sourcePath))
            {
                return new DatabaseImportResult 
                { 
                    Success = false, 
                    Error = "Invalid database file format" 
                };
            }
            
            var result = new DatabaseImportResult();
            
            // Create backup of current database if requested
            if (createBackup)
            {
                var backupPath = await CreateBackupAsync();
                result.BackupPath = backupPath;
                result.Message = $"Backup created at: {backupPath}\n";
            }
            
            // Get the current database path from connection string
            var connectionString = _context.Database.GetDbConnection().ConnectionString;
            var currentDbPath = connectionString.Replace("Data Source=", "");
            
            // Close the current database connection
            await _context.Database.CloseConnectionAsync();
            
            // Replace the database file
            var tempPath = Path.GetTempFileName();
            File.Copy(sourcePath, tempPath, true);
            
            // Delete current database
            if (File.Exists(currentDbPath))
            {
                File.Delete(currentDbPath);
            }
            
            // Move temp file to current database location
            File.Move(tempPath, currentDbPath);
            
            // Reopen connection and verify
            await _context.Database.OpenConnectionAsync();
            
            // Verify import was successful
            var speakerCount = await _context.Speakers.CountAsync();
            var sessionCount = await _context.Sessions.CountAsync();
            var eventCount = await _context.Events.CountAsync();
            
            result.Success = true;
            result.Message += $"Database imported successfully!\n";
            result.Message += $"Imported {speakerCount} speakers, {sessionCount} sessions, {eventCount} events";
            result.TotalRecords = speakerCount + sessionCount + eventCount;
            
            return result;
        }
        catch (Exception ex)
        {
            return new DatabaseImportResult 
            { 
                Success = false, 
                Error = $"Failed to import database: {ex.Message}\n\n{ex}" 
            };
        }
    }
    
    /// <summary>
    /// Creates a backup of the current database
    /// </summary>
    private async Task<string> CreateBackupAsync()
    {
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var backupPath = Path.Combine(
            Path.GetDirectoryName(AppContext.BaseDirectory) ?? ".",
            $"cbe-backup-{timestamp}.db"
        );
        
        var connectionString = _context.Database.GetDbConnection().ConnectionString;
        var currentDbPath = connectionString.Replace("Data Source=", "");
        
        if (File.Exists(currentDbPath))
        {
            await Task.Run(() => File.Copy(currentDbPath, backupPath, true));
        }
        
        return backupPath;
    }
    
    /// <summary>
    /// Validates if a file is a valid SQLite database
    /// </summary>
    private bool IsValidSqliteFile(string filePath)
    {
        try
        {
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
            var header = new byte[16];
            stream.Read(header, 0, 16);
            
            // SQLite file format signature: "SQLite format 3\0"
            var sqliteSignature = new byte[] { 
                0x53, 0x51, 0x4C, 0x69, 0x74, 0x65, 0x20, 0x66, 
                0x6F, 0x72, 0x6D, 0x61, 0x74, 0x20, 0x33, 0x00 
            };
            
            return header.SequenceEqual(sqliteSignature);
        }
        catch
        {
            return false;
        }
    }
}

public class DatabaseImportResult
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public string? Error { get; set; }
    public string? BackupPath { get; set; }
    public int TotalRecords { get; set; }
}

