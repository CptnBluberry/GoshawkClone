using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CBE_Speaker_Manager.Models;
using CBE_Speaker_Manager.Services.Import;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace CBE_Speaker_Manager.ViewModels;

public partial class ImportViewModel : ViewModelBase
{
    private readonly CBEContext _context;
    private readonly ImportService _importService;
    private string? _selectedFilePath;

    [ObservableProperty]
    private string _statusMessage = "Ready to import documents";

    [ObservableProperty]
    private bool _isProcessing;

    [ObservableProperty]
    private bool _hasImportSession;

    [ObservableProperty]
    private string? _currentFileName;

    [ObservableProperty]
    private int _detectedSpeakersCount;

    [ObservableProperty]
    private int _duplicateCount;

    [ObservableProperty]
    private ObservableCollection<ImportSessionViewModel> _importSessions = new();

    [ObservableProperty]
    private ImportSessionViewModel? _selectedSession;

    public ImportViewModel()
    {
        _context = new CBEContext();
        _importService = new ImportService(_context, GetDocumentReaders());
        // Note: Import sessions history will be moved to DataView in future
        // For now, we only show the current import session
    }

    private IEnumerable<IDocumentReader> GetDocumentReaders()
    {
        yield return new WordDocumentReader();
        yield return new PdfDocumentReader();
    }

    partial void OnSelectedSessionChanged(ImportSessionViewModel? value)
    {
        HasImportSession = value != null;
        if (value != null)
        {
            StatusMessage = $"Session: {value.FileName} - {value.Speakers.Count} speakers detected";
        }
        else
        {
            StatusMessage = "Ready to import documents";
        }
    }

    [RelayCommand]
    private async Task SelectFileAsync()
    {
        // This command is now handled by the button click event in the code-behind
    }

    [RelayCommand]
    private async Task StartImportAsync()
    {
        if (string.IsNullOrWhiteSpace(_selectedFilePath))
        {
            StatusMessage = "Please select a file first";
            return;
        }

        try
        {
            IsProcessing = true;
            StatusMessage = "Processing document...";

            var session = await _importService.StartImportAsync(_selectedFilePath, "User");
            
            var viewModel = new ImportSessionViewModel(session);
            ImportSessions.Clear();
            ImportSessions.Add(viewModel);
            SelectedSession = viewModel;
            HasImportSession = true;

            StatusMessage = $"Import complete! {session.ImportSpeakers.Count} speakers detected. Click 'Generate Preview' to analyze for duplicates.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsProcessing = false;
        }
    }

    [RelayCommand]
    private async Task GeneratePreviewAsync()
    {
        if (SelectedSession == null)
        {
            StatusMessage = "No import session selected";
            return;
        }

        try
        {
            IsProcessing = true;
            StatusMessage = "Analyzing speakers for duplicates...";

            var preview = await _importService.GeneratePreviewAsync(SelectedSession.SessionId);
            SelectedSession.UpdateFromPreview(preview);

            DuplicateCount = preview.HighConfidenceMatches + preview.MediumConfidenceMatches + preview.LowConfidenceMatches;
            StatusMessage = $"Preview generated: {preview.NewSpeakers} new speakers, {DuplicateCount} potential duplicates detected";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error generating preview: {ex.Message}";
        }
        finally
        {
            IsProcessing = false;
        }
    }

    [RelayCommand]
    private async Task CommitImportAsync()
    {
        if (SelectedSession == null)
        {
            StatusMessage = "No import session selected";
            return;
        }

        try
        {
            IsProcessing = true;
            StatusMessage = "Committing import...";

            var decisions = SelectedSession.GetSpeakerDecisions();
            var result = await _importService.CommitImportAsync(SelectedSession.SessionId, decisions);

            StatusMessage = $"Import committed: {result.SpeakersImported} imported, {result.SpeakersUpdated} updated, {result.SpeakersSkipped} skipped";
            
            // Clear the current session after commit
            HasImportSession = false;
            SelectedSession = null;
            ImportSessions.Clear();
            ClearSelection();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error committing import: {ex.Message}";
        }
        finally
        {
            IsProcessing = false;
        }
    }

    [RelayCommand]
    private void ClearSelection()
    {
        SelectedSession = null;
        StatusMessage = "Ready to import documents";
    }

    public void SetSelectedFilePath(string path)
    {
        _selectedFilePath = path;
        CurrentFileName = Path.GetFileName(path);
    }
}

/// <summary>
/// ViewModel for a single import session
/// </summary>
public partial class ImportSessionViewModel : ObservableObject
{
    public Guid SessionId { get; }
    public string FileName { get; }
    public long FileSize { get; }
    public string FileType { get; }
    public ImportSessionStatus Status { get; }
    public DateTime CreatedAt { get; }

    [ObservableProperty]
    private ObservableCollection<ImportSpeakerPreviewViewModel> _speakers = new();

    [ObservableProperty]
    private int _highConfidenceMatches;

    [ObservableProperty]
    private int _mediumConfidenceMatches;

    [ObservableProperty]
    private int _lowConfidenceMatches;

    [ObservableProperty]
    private int _newSpeakers;

    [ObservableProperty]
    private bool _previewGenerated;

    public ImportSessionViewModel(ImportSession session)
    {
        SessionId = session.Id;
        FileName = session.FileName;
        FileSize = session.FileSize;
        FileType = session.FileType;
        Status = session.Status;
        CreatedAt = session.CreatedAt;

        if (session.ImportSpeakers != null)
        {
            foreach (var speaker in session.ImportSpeakers)
            {
                Speakers.Add(new ImportSpeakerPreviewViewModel(speaker));
            }
        }
    }

    public void UpdateFromPreview(ImportPreview preview)
    {
        PreviewGenerated = true;
        HighConfidenceMatches = preview.HighConfidenceMatches;
        MediumConfidenceMatches = preview.MediumConfidenceMatches;
        LowConfidenceMatches = preview.LowConfidenceMatches;
        NewSpeakers = preview.NewSpeakers;

        foreach (var speakerPreview in preview.SpeakerPreviews)
        {
            var vm = Speakers.FirstOrDefault(s => s.ImportSpeakerId == speakerPreview.ImportSpeakerId);
            if (vm != null)
            {
                vm.UpdateFromPreview(speakerPreview);
            }
        }
    }

    public Dictionary<Guid, SpeakerAction> GetSpeakerDecisions()
    {
        var decisions = new Dictionary<Guid, SpeakerAction>();
        foreach (var speaker in Speakers)
        {
            if (!string.IsNullOrEmpty(speaker.SelectedAction))
            {
                var action = speaker.SelectedAction switch
                {
                    "Skip" => SpeakerAction.Skip,
                    "Import" => SpeakerAction.Import,
                    "Update" => SpeakerAction.Update,
                    "Merge" => SpeakerAction.Merge,
                    _ => SpeakerAction.Import
                };
                decisions[speaker.ImportSpeakerId] = action;
            }
        }
        return decisions;
    }
}

/// <summary>
/// ViewModel for a single speaker in the import preview
/// </summary>
public partial class ImportSpeakerPreviewViewModel : ObservableObject
{
    public Guid ImportSpeakerId { get; }
    public Guid SessionId { get; }

    [ObservableProperty]
    private string _name;

    [ObservableProperty]
    private string? _affiliation;

    [ObservableProperty]
    private string? _bio;

    [ObservableProperty]
    private ConfidenceLevel _confidenceLevel;

    [ObservableProperty]
    private double _confidenceScore;

    [ObservableProperty]
    private string? _matchExplanation;

    [ObservableProperty]
    private int? _existingSpeakerId;

    [ObservableProperty]
    private string? _existingSpeakerName;

    [ObservableProperty]
    private bool _hasSensitiveData;

    [ObservableProperty]
    private bool _isLogisticsLine;

    [ObservableProperty]
    private string? _selectedAction;

    [ObservableProperty]
    private bool _isSelected = true;

    public List<string> Actions { get; } = new() { "Skip", "Import", "Update", "Merge" };

    public ImportSpeakerPreviewViewModel(ImportSpeaker speaker)
    {
        ImportSpeakerId = speaker.Id;
        SessionId = speaker.SessionId;
        Name = speaker.Name;
        Affiliation = speaker.Affiliation;
        Bio = speaker.Bio;
        ConfidenceLevel = speaker.ConfidenceLevel;
        ConfidenceScore = speaker.ConfidenceScore;
        SelectedAction = "Import";
    }

    public void UpdateFromPreview(ImportSpeakerPreview preview)
    {
        ConfidenceLevel = preview.ConfidenceLevel;
        ConfidenceScore = preview.ConfidenceScore;
        MatchExplanation = preview.Explanation;
        ExistingSpeakerId = preview.ExistingSpeakerId;
        ExistingSpeakerName = preview.ExistingSpeakerName;
        HasSensitiveData = preview.HasSensitiveData;
        IsLogisticsLine = preview.IsLogisticsLine;

        if (ConfidenceLevel == ConfidenceLevel.High)
        {
            SelectedAction = "Merge";
        }
        else if (IsLogisticsLine)
        {
            SelectedAction = "Skip";
            IsSelected = false;
        }
    }

    public string GetActionDescription()
    {
        return SelectedAction switch
        {
            "Import" => "Import as new speaker",
            "Update" => "Update existing speaker",
            "Merge" => "Merge with existing (add as alias)",
            "Skip" => "Skip",
            _ => "Unknown"
        };
    }

    public string GetConfidenceDisplay()
    {
        return ConfidenceLevel switch
        {
            ConfidenceLevel.High => "High Confidence",
            ConfidenceLevel.Medium => "Medium Confidence",
            ConfidenceLevel.Low => "Low Confidence",
            ConfidenceLevel.None => "No Match",
            _ => "Unknown"
        };
    }
}
