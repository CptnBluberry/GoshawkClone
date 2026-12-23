using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CBE_Speaker_Manager.Models;
using CBE_Speaker_Manager.Services;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CBE_Speaker_Manager.ViewModels;

public partial class SearchViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _searchText = string.Empty;
    
    [ObservableProperty]
    private string? _filterYear;
    
    [ObservableProperty]
    private bool _filterYearEnabled;
    
    [ObservableProperty]
    private string? _filterProgram;
    
    [ObservableProperty]
    private bool _filterProgramEnabled;
    
    [ObservableProperty]
    private bool _useRegex;
    
    [ObservableProperty]
    private bool _isSearching;
    
    [ObservableProperty]
    private string _statusMessage = "Enter a search term to find speakers";
    
    [ObservableProperty]
    private ObservableCollection<SearchResult> _searchResults = new();

    private readonly CBEContext _context;
    
    [ObservableProperty]
    private string _deleteConfirmationMessage = string.Empty;
    
    public event Action? AddSpeakerRequested;
    public event Action<int>? EditSpeakerRequested;
    public event Action<int>? DeleteSpeakerRequested;
    public event Action<int, string>? ShowDeleteConfirmation;
    
    public SearchViewModel()
    {
        _context = new CBEContext();
        LoadProgramsForFilter();
    }
    
    partial void OnSearchTextChanged(string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            Task.Run(() => SearchAsync());
        }
        else
        {
            SearchResults.Clear();
            StatusMessage = "Enter a search term to find speakers";
        }
    }
    
    [RelayCommand]
    public async Task SearchAsync()
    {
        // Auto-populate search text with .* if regex is enabled and search text is blank
        if (UseRegex && string.IsNullOrWhiteSpace(SearchText))
        {
            SearchText = ".*";
        }
        
        // Allow search if ANY filter is active (search text, program, or year)
        bool hasSearchText = !string.IsNullOrWhiteSpace(SearchText);
        bool hasProgramFilter = FilterProgramEnabled && !string.IsNullOrEmpty(FilterProgram);
        bool hasYearFilter = FilterYearEnabled && !string.IsNullOrEmpty(FilterYear);
        
        if (!hasSearchText && !hasProgramFilter && !hasYearFilter)
        {
            SearchResults.Clear();
            StatusMessage = "Enter a search term or enable a filter (Program/Year)";
            return;
        }
        
        IsSearching = true;
        StatusMessage = "Searching...";
        
        try
        {
            var searchText = SearchText;
            var useRegex = UseRegex;
            
            // Compile regex if enabled
            Regex? compiledRegex = null;
            if (useRegex && !string.IsNullOrWhiteSpace(SearchText))
            {
                try
                {
                    compiledRegex = new Regex(searchText, RegexOptions.IgnoreCase | RegexOptions.Compiled);
                }
                catch (ArgumentException)
                {
                    StatusMessage = "Invalid regular expression pattern";
                    IsSearching = false;
                    return;
                }
            }
            
            var speakers = await _context.Speakers
                .Include(s => s.Aliases)
                .Include(s => s.SpeakerEvents)
                    .ThenInclude(se => se.Event)
                .ToListAsync();
            
            var filteredSpeakers = speakers.Where(s =>
            {
                // Name/Affiliation match - only check if search text is provided
                bool nameMatch = string.IsNullOrWhiteSpace(SearchText);
                bool affiliationMatch = string.IsNullOrWhiteSpace(SearchText);
                
                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    if (useRegex && compiledRegex != null)
                    {
                        // Regex mode
                        nameMatch = compiledRegex.IsMatch(s.Name) ||
                                    s.Aliases.Any(a => compiledRegex.IsMatch(a.AliasName));
                        affiliationMatch = !string.IsNullOrEmpty(s.Affiliation) && 
                                           compiledRegex.IsMatch(s.Affiliation);
                    }
                    else
                    {
                        // Normal contains mode
                        var searchLower = searchText.ToLower();
                        nameMatch = s.Name.ToLower().Contains(searchLower) ||
                                    s.Aliases.Any(a => a.AliasName.ToLower().Contains(searchLower));
                        affiliationMatch = !string.IsNullOrEmpty(s.Affiliation) &&
                                    s.Affiliation.ToLower().Contains(searchLower);
                    }
                }
                
                // Program filter
                bool programMatch = true;
                if (FilterProgramEnabled && !string.IsNullOrEmpty(FilterProgram))
                {
                    programMatch = s.SpeakerEvents.Any(se => se.Event.ProgramName == FilterProgram);
                }
                
                // Year filter
                bool yearMatch = true;
                if (FilterYearEnabled && !string.IsNullOrEmpty(FilterYear))
                {
                    if (int.TryParse(FilterYear, out int year))
                    {
                        yearMatch = s.SpeakerEvents.Any(se => se.Event.Year == year);
                    }
                }
                
                return nameMatch && affiliationMatch && programMatch && yearMatch;
            }).ToList();
            
            // Build search results
            var results = new List<SearchResult>();
            foreach (var speaker in filteredSpeakers)
            {
                var result = new SearchResult
                {
                    SpeakerId = speaker.SpeakerId,
                    Name = speaker.Name,
                    Affiliation = speaker.Affiliation,
                    AliasCount = speaker.Aliases.Count,
                    EventCount = speaker.SpeakerEvents.Count,
                    Events = speaker.SpeakerEvents.Select(se => new EventSummary
                    {
                        ProgramName = se.Event.ProgramName,
                        Year = se.Event.Year,
                        Location = se.Event.Location ?? "Unknown",
                        TitleAtEvent = se.TitleAtEvent ?? "Speaker"
                    }).ToList()
                };
                results.Add(result);
            }
            
            SearchResults = new ObservableCollection<SearchResult>(results);
            StatusMessage = results.Count > 0 
                ? $"Found {results.Count} speaker(s)" 
                : "No speakers found. Try a different search term.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Search error: {ex.Message}";
        }
        finally
        {
            IsSearching = false;
        }
    }
    
    [RelayCommand]
    private void ClearSearch()
    {
        SearchText = string.Empty;
        FilterYear = null;
        FilterYearEnabled = false;
        FilterProgram = null;
        FilterProgramEnabled = false;
        SearchResults.Clear();
        StatusMessage = "Search cleared";
    }
    
    [RelayCommand]
    private void AddSpeaker()
    {
        AddSpeakerRequested?.Invoke();
    }
    
    [RelayCommand]
    private void EditSpeaker(int speakerId)
    {
        EditSpeakerRequested?.Invoke(speakerId);
    }
    
    [RelayCommand]
    private async Task DeleteSpeakerAsync(int speakerId)
    {
        try
        {
            var speaker = await _context.Speakers
                .Include(s => s.Aliases)
                .Include(s => s.SpeakerEvents)
                    .ThenInclude(se => se.Event)
                .FirstOrDefaultAsync(s => s.SpeakerId == speakerId);
            
            if (speaker == null)
            {
                StatusMessage = "Speaker not found";
                return;
            }
            
            var aliasCount = speaker.Aliases.Count;
            var eventCount = speaker.SpeakerEvents.Count;
            var eventDetails = string.Join("\n  • ", speaker.SpeakerEvents.Select(se => 
                $"{se.Event.ProgramName} ({se.Event.Year})"));
            
            var message = $@"Are you sure you want to delete this speaker?

Speaker: {speaker.Name}
Affiliation: {speaker.Affiliation ?? "N/A"}

This will permanently delete:
  • {aliasCount} alias(es)
  • {eventCount} event link(s)

Affected events:
  • {eventDetails}

This action cannot be undone.";
            
            DeleteConfirmationMessage = message;
            ShowDeleteConfirmation?.Invoke(speakerId, message);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error preparing delete: {ex.Message}";
        }
    }
    
    public async Task ExecuteDeleteAsync(int speakerId)
    {
        try
        {
            var speaker = await _context.Speakers
                .Include(s => s.Aliases)
                .Include(s => s.SpeakerEvents)
                .FirstOrDefaultAsync(s => s.SpeakerId == speakerId);
            
            if (speaker != null)
            {
                _context.Speakers.Remove(speaker);
                await _context.SaveChangesAsync();
                StatusMessage = $"Deleted speaker: {speaker.Name}";
                await SearchAsync(); // Refresh results
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error deleting speaker: {ex.Message}";
        }
    }
    
    private void LoadProgramsForFilter()
    {
        var programs = _context.Events
            .Select(e => e.ProgramName)
            .Distinct()
            .OrderBy(p => p)
            .ToList();
        
        ProgramFilterOptions = new ObservableCollection<string> { "(All)" };
        foreach (var program in programs)
        {
            ProgramFilterOptions.Add(program);
        }
    }
    
    [ObservableProperty]
    private ObservableCollection<string> _programFilterOptions = new();
    
    // Speaker Selection List
    [ObservableProperty]
    private ObservableCollection<SelectedSpeaker> _selectedSpeakers = new();
    
    [ObservableProperty]
    private bool _isSelectionListExpanded = false;
    
    /// <summary>
    /// Add a speaker to the selection list
    /// </summary>
    public void AddToSelection(int speakerId, string speakerName)
    {
        // Check if already in list
        if (SelectedSpeakers.Any(s => s.SpeakerId == speakerId))
        {
            StatusMessage = $"{speakerName} is already in the selection list";
            return;
        }
        
        SelectedSpeakers.Add(new SelectedSpeaker
        {
            SpeakerId = speakerId,
            Name = speakerName,
            AddedDate = DateTime.Now
        });
        
        StatusMessage = $"Added {speakerName} to selection list ({SelectedSpeakers.Count} total)";
    }
    
    /// <summary>
    /// Remove a speaker from the selection list
    /// </summary>
    public void RemoveFromSelection(int speakerId)
    {
        var speaker = SelectedSpeakers.FirstOrDefault(s => s.SpeakerId == speakerId);
        if (speaker != null)
        {
            SelectedSpeakers.Remove(speaker);
            StatusMessage = $"Removed {speaker.Name} from selection list";
        }
    }
    
    /// <summary>
    /// Clear all speakers from the selection list
    /// </summary>
    public void ClearSelection()
    {
        SelectedSpeakers.Clear();
        StatusMessage = "Selection list cleared";
    }
    
    /// <summary>
    /// Get the count of selected speakers
    /// </summary>
    public int SelectedSpeakerCount => SelectedSpeakers.Count;
    
    // Commands for the selection list
    [RelayCommand]
    private void AddToSelection(int speakerId)
    {
        var speaker = SearchResults.FirstOrDefault(s => s.SpeakerId == speakerId);
        if (speaker != null)
        {
            AddToSelection(speakerId, speaker.Name);
        }
    }
    
    [RelayCommand]
    public void RemoveFromSelectionCommand(int speakerId)
    {
        RemoveFromSelection(speakerId);
    }
    [RelayCommand]
    private void ClearSelectionCommand()
    {
        ClearSelection();
    }
    
    public async Task ExportSelectionCommand()
    {
        try
        {
            if (SelectedSpeakers.Count == 0)
            {
                StatusMessage = "No speakers in selection list";
                return;
            }
            
            StatusMessage = "Preparing PDF export...";
            
            // Get selected speaker details from database
            var speakersToExport = new List<Dictionary<string, object>>();
            foreach (var selectedSpeaker in SelectedSpeakers)
            {
                var speaker = await _context.Speakers
                    .Include(s => s.Aliases)
                    .Include(s => s.SpeakerEvents)
                        .ThenInclude(se => se.Event)
                    .FirstOrDefaultAsync(s => s.SpeakerId == selectedSpeaker.SpeakerId);
                
                if (speaker != null)
                {
                    var eventCount = speaker.SpeakerEvents.Count;
                    var aliasCount = speaker.Aliases.Count;
                    var info = $"Affiliation: {speaker.Affiliation ?? "N/A"} | Events: {eventCount} | Aliases: {aliasCount}";
                    
                    speakersToExport.Add(new Dictionary<string, object>
                    {
                        ["Name"] = speaker.Name,
                        ["Info"] = info,
                        ["Notes"] = speaker.Notes ?? "No additional notes"
                    });
                }
            }
            
            // Generate PDF using QuestPDF
            var pdfBytes = PdfExportService.GeneratePdf(speakersToExport);
            
            // Save file to Desktop
            var savePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                                       $"CBE_Speakers_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");
            
            await File.WriteAllBytesAsync(savePath, pdfBytes);
            
            StatusMessage = $"✅ PDF exported successfully!\nSaved to: {savePath}";
            
            // Automatically open the PDF
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = savePath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                StatusMessage += "\n⚠️ Could not open PDF automatically: " + ex.Message;
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Error exporting PDF: {ex.Message}";
        }
    }
public class SearchResult
{
    public int SpeakerId { get; set; }
    public required string Name { get; set; }
    public string? Affiliation { get; set; }
    public int AliasCount { get; set; }
    public int EventCount { get; set; }
    public required List<EventSummary> Events { get; set; }
}

public class EventSummary
{
    public required string ProgramName { get; set; }
    public int Year { get; set; }
    public string? Location { get; set; }
    public string? TitleAtEvent { get; set; }
}

/// <summary>
/// Represents a speaker selected for export/list
/// </summary>
public class SelectedSpeaker
{
    public int SpeakerId { get; set; }
    public required string Name { get; set; }
    public DateTime AddedDate { get; set; }
}

}
