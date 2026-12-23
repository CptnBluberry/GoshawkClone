using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CBE_Speaker_Manager.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace CBE_Speaker_Manager.ViewModels;

public partial class AddEditSpeakerViewModel : ViewModelBase
{
    public event Action CancelRequested;
    public event Action<bool> SaveCompleted;
    private readonly CBEContext _context;
    private readonly Speaker? _existingSpeaker;
    
    [ObservableProperty]
    private string _speakerName = string.Empty;
    
    [ObservableProperty]
    private string _affiliation = string.Empty;
    
    [ObservableProperty]
    private string _notes = string.Empty;
    
    [ObservableProperty]
    private ObservableCollection<SpeakerAliasViewModel> _aliases = new();
    
    [ObservableProperty]
    private ObservableCollection<SpeakerEventViewModel> _speakerEvents = new();
    
    [ObservableProperty]
    private SpeakerAliasViewModel? _selectedAlias;
    
    [ObservableProperty]
    private SpeakerEventViewModel? _selectedEvent;
    
    [ObservableProperty]
    private ObservableCollection<Event> _availableEvents = new();
    
    [ObservableProperty]
    private string _statusMessage = string.Empty;
    
    [ObservableProperty]
    private bool _isEditing;
    
    public int SpeakerId => _existingSpeaker?.SpeakerId ?? 0;
    
    public AddEditSpeakerViewModel(CBEContext context, Speaker? speaker = null)
    {
        _context = context;
        _existingSpeaker = speaker;
        IsEditing = speaker != null;
        
        if (speaker != null)
        {
            LoadSpeakerData(speaker);
            LoadAvailableEvents(); // Also load events when editing
        }
        else
        {
            LoadAvailableEvents();
        }
    }
    
    private void LoadSpeakerData(Speaker speaker)
    {
        SpeakerName = speaker.Name;
        Affiliation = speaker.Affiliation ?? string.Empty;
        Notes = speaker.Notes ?? string.Empty;
        
        foreach (var alias in speaker.Aliases)
        {
            Aliases.Add(new SpeakerAliasViewModel
            {
                AliasId = alias.AliasId,
                AliasName = alias.AliasName,
                SourceFile = alias.SourceFile
            });
        }
        
        foreach (var se in speaker.SpeakerEvents)
        {
            SpeakerEvents.Add(new SpeakerEventViewModel
            {
                EventId = se.EventId,
                EventName = se.Event.ProgramName,
                Year = se.Event.Year,
                Location = se.Event.Location ?? string.Empty,
                TitleAtEvent = se.TitleAtEvent,
                AffiliationAtEvent = se.AffiliationAtEvent,
                Notes = se.Notes
            });
        }
        
        StatusMessage = $"Editing: {speaker.Name}";
    }
    
    private void LoadAvailableEvents()
    {
        var events = _context.Events
            .OrderBy(e => e.ProgramName)
            .ThenByDescending(e => e.Year)
            .ToList();
        
        foreach (var evt in events)
        {
            AvailableEvents.Add(evt);
        }
    }
    
    public void LoadSpeakerForEdit(Speaker speaker)
    {
        SpeakerName = speaker.Name;
        Affiliation = speaker.Affiliation ?? string.Empty;
        Notes = speaker.Notes ?? string.Empty;
        IsEditing = true;
        
        Aliases.Clear();
        foreach (var alias in speaker.Aliases)
        {
            Aliases.Add(new SpeakerAliasViewModel
            {
                AliasId = alias.AliasId,
                AliasName = alias.AliasName,
                SourceFile = alias.SourceFile
            });
        }
        
        // Load available events FIRST so we can look them up
        LoadAvailableEvents();
        
        SpeakerEvents.Clear();
        foreach (var se in speaker.SpeakerEvents)
        {
            var eventVm = new SpeakerEventViewModel
            {
                EventId = se.EventId,
                EventName = se.Event.ProgramName,
                Year = se.Event.Year,
                Location = se.Event.Location ?? string.Empty,
                TitleAtEvent = se.TitleAtEvent,
                AffiliationAtEvent = se.AffiliationAtEvent,
                Notes = se.Notes
            };
            eventVm.InitializeParent(this);
            // Trigger a property changed notification for SelectedEvent so the ComboBox updates
            eventVm.TriggerPropertyChanged(nameof(SpeakerEventViewModel.SelectedEvent));
            SpeakerEvents.Add(eventVm);
        }
        
        StatusMessage = $"Editing: {speaker.Name}";
    }
    
    [RelayCommand]
    private void AddAlias()
    {
        Aliases.Add(new SpeakerAliasViewModel { AliasId = 0, AliasName = string.Empty });
    }
    
    [RelayCommand]
    private void RemoveAlias()
    {
        if (SelectedAlias != null)
        {
            Aliases.Remove(SelectedAlias);
        }
    }
    
    [RelayCommand]
    private void AddEvent()
    {
        var eventVm = new SpeakerEventViewModel
        {
            EventId = 0,
            EventName = string.Empty,
            Year = DateTime.Now.Year,
            Location = string.Empty,
            TitleAtEvent = string.Empty,
            AffiliationAtEvent = string.Empty,
            Notes = string.Empty
        };
        eventVm.InitializeParent(this);
        SpeakerEvents.Add(eventVm);
    }
    
    [RelayCommand]
    private void RemoveEvent()
    {
        if (SelectedEvent != null)
        {
            SpeakerEvents.Remove(SelectedEvent);
        }
    }
    [RelayCommand]
    public async Task<bool> SaveAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(SpeakerName))
            {
                StatusMessage = "Error: Speaker name is required";
                return false;
            }
            
            Speaker speaker;
            
            if (IsEditing && _existingSpeaker != null)
            {
                speaker = _existingSpeaker;
                speaker.Name = SpeakerName;
                speaker.Affiliation = Affiliation;
                speaker.Notes = Notes;
                
                var aliasesToRemove = _existingSpeaker.Aliases
                    .Where(a => !Aliases.Any(a2 => a2.AliasId == a.AliasId))
                    .ToList();
                foreach (var alias in aliasesToRemove)
                {
                    _context.SpeakerAliases.Remove(alias);
                }
                
                foreach (var aliasVm in Aliases)
                {
                    if (aliasVm.AliasId > 0)
                    {
                        var alias = _existingSpeaker.Aliases.First(a => a.AliasId == aliasVm.AliasId);
                        alias.AliasName = aliasVm.AliasName;
                        alias.SourceFile = aliasVm.SourceFile;
                    }
                    else
                    {
                        _existingSpeaker.Aliases.Add(new SpeakerAlias
                        {
                            AliasName = aliasVm.AliasName,
                            SourceFile = aliasVm.SourceFile
                        });
                    }
                }
                
                var eventsToRemove = _existingSpeaker.SpeakerEvents
                    .Where(se => !SpeakerEvents.Any(se2 => se2.EventId == se.EventId))
                    .ToList();
                foreach (var se in eventsToRemove)
                {
                    _context.SpeakerEvents.Remove(se);
                }
                
                foreach (var eventVm in SpeakerEvents)
                {
                    if (eventVm.EventId > 0)
                    {
                        // Try to find existing event link
                        var existingEventLink = _existingSpeaker.SpeakerEvents.FirstOrDefault(s => s.EventId == eventVm.EventId);
                        
                        if (existingEventLink != null)
                        {
                            // Update existing event link
                            existingEventLink.TitleAtEvent = eventVm.TitleAtEvent;
                            existingEventLink.AffiliationAtEvent = eventVm.AffiliationAtEvent;
                            existingEventLink.Notes = eventVm.Notes;
                        }
                        else
                        {
                            // Add new event link (event was selected from dropdown but not yet linked)
                            _existingSpeaker.SpeakerEvents.Add(new SpeakerEvent
                            {
                                EventId = eventVm.EventId,
                                TitleAtEvent = eventVm.TitleAtEvent,
                                AffiliationAtEvent = eventVm.AffiliationAtEvent,
                                Notes = eventVm.Notes
                            });
                        }
                    }
                    else if (eventVm.SelectedEvent != null)
                    {
                        // Add new event link
                        _existingSpeaker.SpeakerEvents.Add(new SpeakerEvent
                        {
                            Event = eventVm.SelectedEvent,
                            TitleAtEvent = eventVm.TitleAtEvent,
                            AffiliationAtEvent = eventVm.AffiliationAtEvent,
                            Notes = eventVm.Notes
                        });
                    }
                }
                
                StatusMessage = $"Updated: {speaker.Name}";
            }
            else
            {
                speaker = new Speaker
                {
                    Name = SpeakerName,
                    Affiliation = Affiliation,
                    Notes = Notes,
                    CreatedDate = DateTime.Now,
                    Aliases = Aliases.Where(a => !string.IsNullOrWhiteSpace(a.AliasName))
                        .Select(a => new SpeakerAlias
                        {
                            AliasName = a.AliasName,
                            SourceFile = a.SourceFile
                        })
                        .ToList(),
                    SpeakerEvents = SpeakerEvents.Where(e => e.SelectedEvent != null)
                        .Select(e => new SpeakerEvent
                        {
                            Event = e.SelectedEvent,
                            TitleAtEvent = e.TitleAtEvent,
                            AffiliationAtEvent = e.AffiliationAtEvent,
                            Notes = e.Notes
                        })
                        .ToList()
                };
                
                _context.Speakers.Add(speaker);
                StatusMessage = $"Added: {speaker.Name}";
            }
            
            await _context.SaveChangesAsync();
                SaveCompleted?.Invoke(true);
                return true;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error saving: {ex.Message}";
            return false;
        }
    }
    
    [RelayCommand]
    public void Cancel()
    {
        CancelRequested?.Invoke();
    }
}

public class SpeakerAliasViewModel
{
    public int AliasId { get; set; }
    public string AliasName { get; set; } = string.Empty;
    public string? SourceFile { get; set; }
}

public class SpeakerEventViewModel : INotifyPropertyChanged
{
    private int _eventId;
    private string _eventName = string.Empty;
    private int _year;
    private string _location = string.Empty;
    private string? _titleAtEvent;
    private string? _affiliationAtEvent;
    private string? _notes;
    private Event? _selectedEvent;
    
    // Reference to parent ViewModel for looking up events
    private AddEditSpeakerViewModel? _parentViewModel;
    
    public int EventId
    {
        get => _eventId;
        set { _eventId = value; OnPropertyChanged(); }
    }
    
    public string EventName
    {
        get => _eventName;
        set { _eventName = value; OnPropertyChanged(); }
    }
    
    public int Year
    {
        get => _year;
        set { _year = value; OnPropertyChanged(); }
    }
    
    public string Location
    {
        get => _location;
        set { _location = value; OnPropertyChanged(); }
    }
    
    public string? TitleAtEvent
    {
        get => _titleAtEvent;
        set { _titleAtEvent = value; OnPropertyChanged(); }
    }
    
    public string? AffiliationAtEvent
    {
        get => _affiliationAtEvent;
        set { _affiliationAtEvent = value; OnPropertyChanged(); }
    }
    
    public string? Notes
    {
        get => _notes;
        set { _notes = value; OnPropertyChanged(); }
    }
    
    // Helper method to initialize parent reference
    public void InitializeParent(AddEditSpeakerViewModel parent)
    {
        _parentViewModel = parent;
    }
    
    // Helper property for ComboBox binding
    // When you select an event, it auto-populates Year and Location from the database
    public Event? SelectedEvent
    {
        get
        {
            // If we have an EventId, try to look up the event from AvailableEvents
            if (EventId > 0 && _parentViewModel != null)
            {
                return _parentViewModel.AvailableEvents.FirstOrDefault(e => e.EventId == EventId);
            }
            return _selectedEvent;
        }
        set
        {
            if (value != null)
            {
                EventId = value.EventId;
                EventName = value.ProgramName;
                Year = value.Year;  // Auto-populate from the selected event
                Location = value.Location ?? string.Empty;
                _selectedEvent = value;
                OnPropertyChanged(nameof(SelectedEvent));
            }
            else
            {
                EventId = 0;
                EventName = string.Empty;
                Year = 0;
                Location = string.Empty;
                _selectedEvent = null;
                OnPropertyChanged(nameof(SelectedEvent));
            }
        }
    }
    
    public event PropertyChangedEventHandler? PropertyChanged;
    
    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
    
    public void TriggerPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        OnPropertyChanged(propertyName);
    }
}