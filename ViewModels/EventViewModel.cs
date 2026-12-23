using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CBE_Speaker_Manager.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using CBE_Speaker_Manager.Services;

namespace CBE_Speaker_Manager.ViewModels;

public partial class EventViewModel : ViewModelBase
{
    private readonly CBEContext _context;
    
    [ObservableProperty]
    private ObservableCollection<EventListItem> _eventList = new();
    
    [ObservableProperty]
    private Event? _selectedEvent;
    
    [ObservableProperty]
    private bool _isEventListSelected;
    
    [ObservableProperty]
    private string _statusMessage = "Select an event or create a new one";
    
    // New Event Form Fields
    [ObservableProperty]
    private string _newEventProgramName = "Energy Executive Course";
    
    [ObservableProperty]
    private int _newEventYear = DateTime.Now.Year;
    
    [ObservableProperty]
    private DateTimeOffset? _newEventStartDatePicker;
    
    [ObservableProperty]
    private DateTimeOffset? _newEventEndDatePicker;
    
    [ObservableProperty]
    private string _newEventLocation = "";
    
    [ObservableProperty]
    private bool _showNewEventForm;
    
    // Session Management
    [ObservableProperty]
    private ObservableCollection<SessionViewModel> _selectedSessions = new();
    
    [ObservableProperty]
    private string? _selectedDay;
    
    [ObservableProperty]
    private ObservableCollection<string> _daysList = new();
    
    [ObservableProperty]
    private ObservableCollection<SessionGridViewModel> _gridSessions = new();
    
    [ObservableProperty]
    private ObservableCollection<string> _timeLabels = new();
    
    [ObservableProperty]
    private DateOnly _calendarStartDate = DateOnly.FromDateTime(DateTime.Today);
    
    [ObservableProperty]
    private ObservableCollection<string> _calendarDays = new();
    
    private List<string> _programsCache = new();
    public IEnumerable<string> Programs 
    { 
        get 
        {
            // Refresh cache from database
            _programsCache = _context.Programs.Where(p => p.IsActive).OrderBy(p => p.Name).Select(p => p.Name).ToList();
            return _programsCache;
        }
    }
    
    /// <summary>
    /// Call this to refresh the programs list after adding/deleting programs externally
    /// </summary>
    public void RefreshPrograms()
    {
        _programsCache = _context.Programs.Where(p => p.IsActive).OrderBy(p => p.Name).Select(p => p.Name).ToList();
        OnPropertyChanged(nameof(Programs));
    }
    
    public EventViewModel()
    {
        _context = new CBEContext();
        LoadEvents();
        InitializeTimeLabels();
    }
    
    private void InitializeTimeLabels()
    {
        // Generate time labels from 6 AM to 10 PM
        TimeLabels.Clear();
        for (int hour = 6; hour <= 22; hour++)
        {
            var time = new TimeSpan(hour, 0, 0);
            // Format: "6 AM", "7 AM", etc.
            string period = hour >= 12 ? "PM" : "AM";
            int displayHour = hour > 12 ? hour - 12 : hour;
            if (displayHour == 0) displayHour = 12;
            TimeLabels.Add($"{displayHour} {period}");
        }
    }
    
    private void LoadEvents()
    {
        try
        {
            var events = _context.Events
                .OrderBy(e => e.ProgramName)
                .ThenByDescending(e => e.Year)
                .ToList();
            
            EventList.Clear();
            foreach (var ev in events)
            {
                EventList.Add(new EventListItem
                {
                    EventId = ev.EventId,
                    ProgramName = ev.ProgramName,
                    Year = ev.Year,
                    Location = ev.Location ?? "Unknown",
                    DisplayName = $"{ev.ProgramName} {ev.Year}"
                });
            }
            
            StatusMessage = $"Loaded {EventList.Count} events";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error loading events: {ex.Message}";
        }
    }
    
    [RelayCommand]
    private void SelectEvent(EventListItem? item)
    {
        if (item == null) return;
        
        SelectedEvent = _context.Events
            .Include(e => e.Sessions)
                .ThenInclude(s => s.SessionSpeakers)
                    .ThenInclude(ss => ss.Speaker)
            .Include(e => e.SpeakerEvents)
                .ThenInclude(se => se.Speaker)
            .FirstOrDefault(e => e.EventId == item.EventId);
        
        if (SelectedEvent != null)
        {
            IsEventListSelected = true;
            ShowNewEventForm = false;
            StatusMessage = $"Selected: {SelectedEvent.ProgramName} {SelectedEvent.Year}";
            
            // Load sessions into view model
            LoadSessions();
        }
    }
    
    [RelayCommand]
    private void ShowNewEvent()
    {
        SelectedEvent = null;
        IsEventListSelected = false;
        ShowNewEventForm = true;
        StatusMessage = "Create a new event";
    }
    
    [RelayCommand]
    private async Task SaveNewEventAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(NewEventProgramName))
            {
                StatusMessage = "Program name is required";
                return;
            }
            
            // Extract the actual program name from ComboBoxItem if needed
            string programName = NewEventProgramName switch
            {
                string s when s.Contains("Energy Executive Course") => "Energy Executive Course",
                string s when s.Contains("Energy Executive Summit") => "Energy Executive Summit",
                string s when s.Contains("Legislative Energy Horizon Institute") => "Legislative Energy Horizon Institute",
                _ => NewEventProgramName
            };
            
            var newEvent = new Event
            {
                ProgramName = programName,
                Year = NewEventYear,
                StartDate = NewEventStartDatePicker.HasValue ? DateOnly.FromDateTime(NewEventStartDatePicker.Value.DateTime) : null,
                EndDate = NewEventEndDatePicker.HasValue ? DateOnly.FromDateTime(NewEventEndDatePicker.Value.DateTime) : null,
                Location = string.IsNullOrWhiteSpace(NewEventLocation) ? null : NewEventLocation,
                Sessions = new List<Session>(),
                SpeakerEvents = new List<SpeakerEvent>()
            };
            
            _context.Events.Add(newEvent);
            await _context.SaveChangesAsync();
            
            // Reload event list
            LoadEvents();
            
            // Select the new event
            var newItem = EventList.FirstOrDefault(e => e.EventId == newEvent.EventId);
            if (newItem != null)
            {
                SelectEventCommand.Execute(newItem);
            }
            
            // Reset form
            ShowNewEventForm = false;
            NewEventLocation = "";
            NewEventStartDatePicker = null;
            NewEventEndDatePicker = null;
            NewEventProgramName = "Energy Executive Course";
            
            StatusMessage = $"Created new event: {newEvent.ProgramName} {newEvent.Year}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error creating event: {ex.Message}";
        }
    }
    
    [RelayCommand]
    private void CancelNewEvent()
    {
        ShowNewEventForm = false;
        StatusMessage = "Event creation cancelled";
    }
    
    [RelayCommand]
    private async Task DeleteEventAsync()
    {
        if (SelectedEvent == null) return;
        
        try
        {
            var eventToDelete = await _context.Events
                .Include(e => e.Sessions)
                .Include(e => e.SpeakerEvents)
                .FirstOrDefaultAsync(e => e.EventId == SelectedEvent.EventId);
            
            if (eventToDelete == null) return;
            
            // For now, just delete with confirmation via status message
            // A proper dialog would be created in the View
            StatusMessage = $"Deleting: {eventToDelete.ProgramName} {eventToDelete.Year} - {eventToDelete.Sessions.Count} sessions, {eventToDelete.SpeakerEvents.Count} speakers will be removed";
            
            _context.Events.Remove(eventToDelete);
            await _context.SaveChangesAsync();
            
            SelectedEvent = null;
            IsEventListSelected = false;
            LoadEvents();
            
            StatusMessage = $"Deleted event: {eventToDelete.ProgramName} {eventToDelete.Year}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error deleting event: {ex.Message}";
        }
    }
    
    // Session Management Methods
    public void LoadSessions(bool filterByCalendarWeek = false)
    {
        if (SelectedEvent == null) return;
        
        SelectedSessions.Clear();
        DaysList.Clear();
        GridSessions.Clear();
        
        List<Session> sessions;
        
        if (filterByCalendarWeek)
        {
            var weekStart = CalendarStartDate;
            var weekEnd = weekStart.AddDays(6);
            
            sessions = SelectedEvent.Sessions
                .Where(s => s.SessionDate.HasValue && 
                           s.SessionDate.Value >= weekStart && 
                           s.SessionDate.Value <= weekEnd)
                .OrderBy(s => s.StartTime)
                .ToList();
            
            StatusMessage = $"Loaded {sessions.Count} sessions for week of {weekStart}";
        }
        else
        {
            sessions = SelectedEvent.Sessions
                .OrderBy(s => s.StartTime)
                .ToList();
            
            StatusMessage = $"Loaded {sessions.Count} sessions";
        }
        
        System.Diagnostics.Debug.WriteLine($"[LoadSessions] Found {sessions.Count} sessions (filter: {filterByCalendarWeek})");
        foreach (var s in sessions)
        {
            System.Diagnostics.Debug.WriteLine($"[LoadSessions] Session '{s.Title}' - StartTime: {s.StartTime}, Day: {s.DayOfWeek}, Date: {s.SessionDate}");
        }
        
        var uniqueDays = sessions
            .Where(s => !string.IsNullOrEmpty(s.DayOfWeek))
            .Select(s => s.DayOfWeek!)
            .Distinct()
            .ToList();
        
        foreach (var day in uniqueDays)
        {
            DaysList.Add(day);
        }
        
        foreach (var session in sessions)
        {
            SelectedSessions.Add(new SessionViewModel(session));
            GridSessions.Add(new SessionGridViewModel(session));
        }
    }
    
    [RelayCommand]
    private void AddNewSession()
    {
        if (SelectedEvent == null)
        {
            StatusMessage = "No event selected";
            return;
        }
        
        // Note: Dialog opening is handled in the View's code-behind
        // This command just signals that a new session should be added
        StatusMessage = "Opening session dialog...";
    }
    
    [RelayCommand]
    private void SelectDay(string? day)
    {
        SelectedDay = day;
        // Filter sessions by day
        LoadSessions();
    }
    
    // Session Edit/Delete methods - exposed as commands for direct binding
    [RelayCommand]
    private async Task EditSessionAsync(SessionViewModel? session)
    {
        System.Diagnostics.Debug.WriteLine($"[EditSessionCommand] Called with session: {session?.Title}");
        
        if (session == null)
        {
            System.Diagnostics.Debug.WriteLine("[EditSessionCommand] Session is null");
            StatusMessage = "No session selected";
            return;
        }
        
        if (SelectedEvent == null)
        {
            System.Diagnostics.Debug.WriteLine("[EditSessionCommand] SelectedEvent is null");
            StatusMessage = "No event selected";
            return;
        }
        
        System.Diagnostics.Debug.WriteLine($"[EditSessionCommand] Opening edit dialog for: {session.Title}");
        
        // The dialog will be opened from the View's code-behind since it needs UI context
        // This command just signals the View to open the dialog
        StatusMessage = $"Editing session: {session.Title}";
    }
    
    [RelayCommand]
    private async Task DeleteSessionAsync(SessionViewModel? session)
    {
        System.Diagnostics.Debug.WriteLine($"[DeleteSessionCommand] Called with session: {session?.Title}");
        
        if (session == null)
        {
            System.Diagnostics.Debug.WriteLine("[DeleteSessionCommand] Session is null");
            StatusMessage = "No session selected";
            return;
        }
        
        try
        {
            var sessionToDelete = await _context.Sessions
                .Include(s => s.SessionSpeakers)
                .FirstOrDefaultAsync(s => s.SessionId == session.SessionId);
            
            if (sessionToDelete == null)
            {
                StatusMessage = "Session not found";
                return;
            }
            
            _context.Sessions.Remove(sessionToDelete);
            await _context.SaveChangesAsync();
            
            // Reload sessions
            LoadSessions();
            
            StatusMessage = $"Deleted session: {sessionToDelete.Title}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error deleting session: {ex.Message}";
        }
    }
    
    public void UpdateCalendarDays()
    {
        CalendarDays.Clear();
        for (int i = 0; i < 7; i++)
        {
            var currentDay = CalendarStartDate.AddDays(i).ToDateTime(TimeOnly.MinValue);
            string dayName = currentDay.ToString("dddd");
            string dateStr = currentDay.ToString("MMM d");
            CalendarDays.Add($"{dayName}, {dateStr}");
        }
        
        if (SelectedEvent != null)
        {
            LoadSessions(filterByCalendarWeek: true);
        }
    }
    
    [RelayCommand]
    private void PreviousWeek()
    {
        CalendarStartDate = CalendarStartDate.AddDays(-7);
        UpdateCalendarDays();
    }
    
    [RelayCommand]
    private void NextWeek()
    {
        CalendarStartDate = CalendarStartDate.AddDays(7);
        UpdateCalendarDays();
    }
    
    [RelayCommand]
    private async Task ExportScheduleToPdfAsync()
    {
        if (SelectedEvent == null)
        {
            StatusMessage = "No event selected";
            return;
        }
        
        try
        {
            StatusMessage = "Generating PDF schedule...";
            
            var selected = SelectedEvent;
            var sessions = selected.Sessions.ToList();
            if (sessions.Count == 0)
            {
                StatusMessage = "No sessions to export";
                return;
            }
            
            var pdfBytes = GenerateSchedulePdf(selected, sessions);
            var savePath = await PdfExportService.SaveAsync(
                $"{selected.ProgramName}_{selected.Year}_Schedule", pdfBytes);

            StatusMessage = $"Schedule exported to: {savePath}";
            
            // Open the PDF file with the default application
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
                System.Diagnostics.Debug.WriteLine($"[ExportPDF] Could not open PDF: {ex.Message}");
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error exporting PDF: {ex.Message}";
            System.Diagnostics.Debug.WriteLine($"[ExportPDF] Error: {ex}");
        }
    }
    
    [RelayCommand]
    private async Task ImportScheduleAsync()
    {
        try
        {
            StatusMessage = "Opening import dialog...";
            
            // The import dialog will be opened from the View's code-behind
            // This command just signals the View to open the dialog
            StatusMessage = "Import schedule from text files - dialog will open";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error preparing import: {ex.Message}";
        }
    }
    
    // Old text file import - replaced by new Word/PDF import workflow in ImportViewModel
    // public async Task PerformImportAsync(string textDirectory)
    // {
    //     try
    //     {
    //         StatusMessage = $"Importing data from {textDirectory}...";
    //         
    //         var importService = new ImportService(_context);
    //         var result = await importService.ImportAllAsync(textDirectory);
    //         
    //         // Reload events to show newly imported data
    //         LoadEvents();
    //         
    //         var status = result.Status == ImportStatus.Completed ? "Completed" : "Completed with errors";
    //         StatusMessage = $"Import {status}: {result.FilesProcessed} files, {result.RecordsCreated} records created";
    //         
    //         if (result.Errors.Count > 0)
    //         {
    //             foreach (var error in result.Errors)
    //             {
    //                 System.Diagnostics.Debug.WriteLine($"[Import] {error}");
    //             }
    //         }
    //     }
    //     catch (Exception ex)
    //     {
    //         StatusMessage = $"Import failed: {ex.Message}";
    //     }
    // }
    
    private static byte[] GenerateSchedulePdf(Event selected, List<Session> sessions)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(50);
                
                page.Content().PaddingVertical(20).Column(col =>
                {
                    col.Item().Text($"{selected.ProgramName} {selected.Year}")
                        .FontSize(24).Bold().FontColor(Colors.Black);
                    
                    if (!string.IsNullOrEmpty(selected.Location))
                    {
                        col.Item().Text(selected.Location)
                            .FontSize(14).FontColor(Colors.Black);
                    }
                    
                    col.Item().PaddingTop(20).LineHorizontal(1);
                    
                    var groups = sessions.GroupBy(s => s.SessionDate)
                        .OrderBy(g => !g.Key.HasValue)
                        .ThenBy(g => g.Key);

                    foreach (var group in groups)
                    {
                        var heading = group.Key is DateOnly date
                            ? date.ToString("dddd, MMMM d, yyyy")
                            : "Date TBD";
                        col.Item().PaddingTop(15).Text(heading)
                            .FontSize(16).Bold().FontColor(Colors.Black);

                        foreach (var session in group.OrderBy(s => s.StartTime ?? TimeSpan.MaxValue))
                        {
                            col.Item().PaddingTop(10).Column(sessionCol =>
                            {
                                var timeStr = SessionGridViewModel.FormatTimeDisplay(session.StartTime, session.EndTime);
                                if (!session.SessionDate.HasValue && !string.IsNullOrWhiteSpace(session.DayOfWeek))
                                    timeStr = $"{session.DayOfWeek}, {timeStr}";

                                sessionCol.Item().Text($"{timeStr} - {session.Title}")
                                    .FontSize(12).FontColor(Colors.Black);
                                
                                var speakerNames = session.SessionSpeakers
                                    .Select(ss => ss.Speaker?.Name)
                                    .Where(n => !string.IsNullOrEmpty(n))
                                    .ToList();
                                
                                if (speakerNames.Any())
                                {
                                    sessionCol.Item().Text(string.Join(", ", speakerNames))
                                        .FontSize(11).FontColor(Colors.Black);
                                }
                                
                                var metaInfo = new List<string>();
                                if (!string.IsNullOrEmpty(session.Room))
                                    metaInfo.Add($"Room: {session.Room}");
                                if (!string.IsNullOrEmpty(session.SessionType))
                                    metaInfo.Add(session.SessionType);
                                
                                if (metaInfo.Any())
                                {
                                    sessionCol.Item().Text(string.Join(" | ", metaInfo))
                                        .FontSize(10).FontColor(Colors.Black);
                                }
                            });
                        }
                    }
                });
                
                page.Footer().AlignCenter().PaddingTop(20).Text(text =>
                {
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }
}

public class EventListItem
{
    public int EventId { get; set; }
    public required string ProgramName { get; set; }
    public int Year { get; set; }
    public required string Location { get; set; }
    public required string DisplayName { get; set; }
}

public static class ProgramOptions
{
    public static readonly string[] Programs = new[]
    {
        "Energy Executive Course",
        "Energy Executive Summit",
        "Legislative Energy Horizon Institute"
    };
}
