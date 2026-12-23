using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CBE_Speaker_Manager.Models;
using CBE_Speaker_Manager.Services;
using Microsoft.EntityFrameworkCore;

namespace CBE_Speaker_Manager.ViewModels;

public partial class JsonImportViewModel : ObservableObject
{
    private readonly Window _dialog;
    private readonly CBEContext _context;
    
    [ObservableProperty]
    private string _llmPrompt = "You are a data extraction assistant. Extract speaker and session information.\n\n" +
        "CRITICAL RULES:\n" +
        "1. ONLY extract actual PEOPLE as speakers - NOT meals, locations, logistics\n" +
        "2. Session titles are NOT speakers (e.g., Breakfast, Energy Panel)\n" +
        "3. Look for: Name1, Name2, Moderator: Name3 or Speaker: Name\n" +
        "4. Each speaker must have first AND last name\n" +
        "5. Skip: times, rooms, meal names, bus, wifi, logistics\n\n" +
        "OUTPUT ONLY valid JSON. No markdown, no explanations.\n\n" +
        "Example NOT to do: Breakfast, Terrace Cafe, 8:00-9:00, Energy Landscape\n" +
        "Example TO do: David Groarke, John Pressley + Jane Smith, Moderator: Bob Johnson";

    [ObservableProperty]
    private string _jsonSchemaExample = "{ speakers: [{ name: David Groarke, affiliation: DOE-Retired, aliases: [D. Groarke] }], sessions: [{ title: Changing Energy Landscape, startTime: 09:00, endTime: 10:00, date: 2024-03-15, room: Room A, speakerNames: [David Groarke] }] }";

    [ObservableProperty] private string _selectedFilePath = string.Empty;
    [ObservableProperty] private string _validationMessage = string.Empty;
    [ObservableProperty] private bool _hasValidationErrors;
    [ObservableProperty] private bool _canImport;

    public JsonImportViewModel(Window dialog) { _dialog = dialog; _context = new CBEContext(); }

    [RelayCommand]
    private void CopyPrompt() { ValidationMessage = "Prompt copied! Paste into LLM with your document."; HasValidationErrors = false; }

    [RelayCommand]
    private async Task OpenFilePicker()
    {
        if (_dialog is not Window window) return;
        
        var topLevel = window.StorageProvider;
        var files = await topLevel.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Select JSON File",
            AllowMultiple = false
        });

        if (files.Count > 0)
        {
            SelectedFilePath = files[0].Path.LocalPath;
            ValidationMessage = "File selected! Click Import JSON to proceed.";
            CanImport = true;
        }
    }

    [RelayCommand]
    private async Task ProcessWithMindRouter()
    {
        if (string.IsNullOrWhiteSpace(SelectedFilePath) || !Directory.Exists(SelectedFilePath))
        {
            ValidationMessage = "Select a valid folder first";
            return;
        }

        ValidationMessage = "Processing with MindRouter...";
        HasValidationErrors = false;

        try
        {
            var service = new MindRouterService();
            var folderPath = SelectedFilePath;
            var docFiles = Directory.EnumerateFiles(folderPath, "*.*", SearchOption.TopDirectoryOnly)
                .Where(f => new[] { ".docx", ".doc", ".pdf", ".txt" }.Contains(Path.GetExtension(f).ToLower()))
                .ToList();

            if (docFiles.Count == 0)
            {
                ValidationMessage = "No documents found in folder";
                return;
            }

            int importedSpeakers = 0;
            int importedSessions = 0;

            foreach (var docFile in docFiles)
            {
                ValidationMessage = $"Processing: {Path.GetFileName(docFile)}...";
                var extractedData = await service.ProcessDocumentAsync(docFile);

                // Import speakers
                foreach (var s in extractedData.Speakers)
                {
                    if (await _context.Speakers.AllAsync(x => x.Name.ToLower() != s.Name.ToLower()))
                    {
                        _context.Speakers.Add(new Speaker 
                        { 
                            Name = s.Name, 
                            Affiliation = s.Affiliation,
                            Bio = s.Bio,
                            CreatedAt = DateTime.UtcNow,
                            Aliases = s.Aliases.Select(a => new SpeakerAlias { AliasName = a }).ToList(),
                            SpeakerEvents = new List<SpeakerEvent>()
                        });
                        await _context.SaveChangesAsync();
                        importedSpeakers++;
                    }
                }

                // Import sessions
                foreach (var ses in extractedData.Sessions)
                {
                    _context.Sessions.Add(new Session
                    {
                        Title = ses.Title,
                        StartTime = TimeSpan.TryParse(ses.StartTime, out var st) ? st : TimeSpan.Zero,
                        EndTime = TimeSpan.TryParse(ses.EndTime, out var et) ? et : TimeSpan.Zero,
                        Room = ses.Room,
                        SessionDate = !string.IsNullOrEmpty(ses.Date) && DateOnly.TryParse(ses.Date, out var d) ? d : null,
                        SourceFile = Path.GetFileName(docFile),
                        IsCancelled = false,
                        SessionSpeakers = new List<SessionSpeaker>()
                    });
                    await _context.SaveChangesAsync();
                    importedSessions++;
                }
            }

            ValidationMessage = $"MindRouter processed: {importedSpeakers} speakers and {importedSessions} sessions imported";
            CanImport = false;
            await Task.Delay(3000);
            _dialog.Close();
        }
        catch (Exception ex)
        {
            ValidationMessage = $"Error: {ex.Message}";
            HasValidationErrors = true;
        }
    }
    [RelayCommand] private void CloseDialog() => _dialog.Close();

    [RelayCommand]
    private async Task ImportJson()
    {
        if (string.IsNullOrWhiteSpace(SelectedFilePath) || !File.Exists(SelectedFilePath)) { ValidationMessage = "Select valid JSON file"; HasValidationErrors = true; return; }
        try
        {
            var json = await File.ReadAllTextAsync(SelectedFilePath);
            var data = JsonSerializer.Deserialize<ImportJsonData>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (data == null) throw new Exception("Invalid JSON");

            int count = 0;
            foreach (var s in data.Speakers)
            {
                if (await _context.Speakers.AllAsync(x => x.Name.ToLower() != s.Name.ToLower()))
                {
                    _context.Speakers.Add(new Speaker { Name = s.Name, Affiliation = s.Affiliation });
                    await _context.SaveChangesAsync(); count++;
                }
            }
            foreach (var ses in data.Sessions) _context.Sessions.Add(new Session { Title = ses.Title, StartTime = TimeSpan.TryParse(ses.StartTime, out var st) ? st : TimeSpan.Zero, EndTime = TimeSpan.TryParse(ses.EndTime, out var et) ? et : TimeSpan.Zero, Room = ses.Room });
            await _context.SaveChangesAsync();
            ValidationMessage = $"Imported {count} speakers and {data.Sessions.Count} sessions"; CanImport = false;
            await Task.Delay(2000); _dialog.Close();
        }
        catch (Exception ex) { ValidationMessage = $"Error: {ex.Message}"; HasValidationErrors = true; }
    }
}

public class ImportJsonData { public List<SpeakerData> Speakers { get; set; } = new(); public List<SessionData> Sessions { get; set; } = new(); }
public class SpeakerData { public string Name { get; set; } = string.Empty; public string? Affiliation { get; set; } public List<string> Aliases { get; set; } = new(); }
public class SessionData { public string Title { get; set; } = string.Empty; public string StartTime { get; set; } = string.Empty; public string EndTime { get; set; } = string.Empty; public string? Date { get; set; } public string? Room { get; set; } public List<string> SpeakerNames { get; set; } = new(); }

