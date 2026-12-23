using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CBE_Speaker_Manager.Models;
using Microsoft.EntityFrameworkCore;

namespace CBE_Speaker_Manager.Services.Import;

/// <summary>
/// Orchestrates the document import process from upload to data persistence
/// </summary>
public class ImportService
{
    private readonly CBEContext _context;
    private readonly IEnumerable<IDocumentReader> _readers;
    private readonly DuplicateDetector _duplicateDetector;

    public ImportService(
        CBEContext context,
        IEnumerable<IDocumentReader> readers)
    {
        _context = context;
        _readers = readers;
        _duplicateDetector = new DuplicateDetector(context);
    }

    /// <summary>
    /// Creates a new import session and processes the uploaded document
    /// </summary>
    public async Task<ImportSession> StartImportAsync(string filePath, string userId)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentNullException(nameof(filePath));

        if (!File.Exists(filePath))
            throw new FileNotFoundException("Document not found", filePath);

        var fileInfo = new FileInfo(filePath);
        var extension = fileInfo.Extension.ToLower();

        var reader = _readers.FirstOrDefault(r => r.SupportedExtensions.Contains(extension));
        if (reader == null)
        {
            throw new NotSupportedException($"Unsupported file type: {extension}");
        }

        var session = new ImportSession
        {
            FileName = fileInfo.Name,
            FileSize = fileInfo.Length,
            FileType = extension,
            Status = ImportSessionStatus.Processing,
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow,
            StartedAt = DateTime.UtcNow
        };

        _context.ImportSessions.Add(session);
        await _context.SaveChangesAsync();

        try
        {
            var text = await reader.ExtractTextAsync(filePath);
            var metadata = await reader.GetMetadataAsync(filePath);

            // Create document with the session ID
            var document = new ImportDocument
            {
                SessionId = session.Id,
                Title = metadata.Title ?? Path.GetFileNameWithoutExtension(fileInfo.Name),
                Author = metadata.Author,
                PageCount = metadata.PageCount,
                ExtractedText = text
            };
            _context.ImportDocuments.Add(document);

            var speakers = ParseSpeakers(text, session.Id);
            foreach (var speaker in speakers)
            {
                speaker.SessionId = session.Id;
            }
            _context.ImportSpeakers.AddRange(speakers);

            session.Status = ImportSessionStatus.NeedsReview;

            await _context.SaveChangesAsync();
            await LogImportEventAsync(session.Id, ImportEventType.Info, $"Import started for {fileInfo.Name} ({speakers.Count} speakers detected)");

            return session;
        }
        catch (Exception ex)
        {
            session.Status = ImportSessionStatus.Failed;
            session.ErrorMessage = ex.Message;
            await LogImportEventAsync(session.Id, ImportEventType.Error, ex.Message);
            await _context.SaveChangesAsync();
            throw;
        }
    }

    /// <summary>
    /// Analyzes speakers for duplicates and generates preview data
    /// </summary>
    public async Task<ImportPreview> GeneratePreviewAsync(Guid sessionId)
    {
        var session = await _context.ImportSessions
            .Include(s => s.ImportSpeakers)
            .Include(s => s.Document)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null)
            throw new InvalidOperationException($"Session {sessionId} not found");

        if (session.Status != ImportSessionStatus.NeedsReview)
            throw new InvalidOperationException($"Session must be in NeedsReview status. Current: {session.Status}");

        var preview = new ImportPreview
        {
            SessionId = sessionId,
            TotalSpeakers = session.ImportSpeakers.Count,
            CreatedAt = DateTime.UtcNow
        };

        foreach (var speaker in session.ImportSpeakers)
        {
            var speakerPreview = await AnalyzeSpeakerAsync(speaker, session);
            preview.SpeakerPreviews.Add(speakerPreview);
        }

        preview.HighConfidenceMatches = preview.SpeakerPreviews.Count(p => p.ConfidenceLevel == ConfidenceLevel.High);
        preview.MediumConfidenceMatches = preview.SpeakerPreviews.Count(p => p.ConfidenceLevel == ConfidenceLevel.Medium);
        preview.LowConfidenceMatches = preview.SpeakerPreviews.Count(p => p.ConfidenceLevel == ConfidenceLevel.Low);
        preview.NewSpeakers = preview.SpeakerPreviews.Count(p => p.ConfidenceLevel == ConfidenceLevel.None);
        preview.SensitiveDataDetected = preview.SpeakerPreviews.Count(p => p.HasSensitiveData);
        preview.LogisticsLinesFiltered = preview.SpeakerPreviews.Count(p => p.IsLogisticsLine);

        _context.ImportPreviews.Add(preview);
        await _context.SaveChangesAsync();
        await LogImportEventAsync(sessionId, ImportEventType.Info, $"Preview generated: {preview.NewSpeakers} new, {preview.HighConfidenceMatches} high-confidence matches");

        return preview;
    }

    /// <summary>
    /// Commits the import after user confirmation
    /// </summary>
    public async Task<ImportResult> CommitImportAsync(Guid sessionId, Dictionary<Guid, SpeakerAction> userDecisions)
    {
        var session = await _context.ImportSessions
            .Include(s => s.ImportSpeakers)
            .Include(s => s.Document)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null)
            throw new InvalidOperationException($"Session {sessionId} not found");

        if (session.Status != ImportSessionStatus.NeedsReview)
            throw new InvalidOperationException($"Session must be in NeedsReview status. Current: {session.Status}");

        var result = new ImportResult
        {
            SessionId = sessionId,
            SpeakersImported = 0,
            SpeakersUpdated = 0,
            SpeakersSkipped = 0,
            Errors = new List<string>()
        };

        try
        {
            foreach (var speaker in session.ImportSpeakers)
            {
                var action = userDecisions.TryGetValue(speaker.Id, out var userAction) ? userAction : SpeakerAction.Skip;

                switch (action)
                {
                    case SpeakerAction.Import:
                        await CreateNewSpeakerAsync(speaker, result);
                        break;
                    case SpeakerAction.Update:
                        await UpdateExistingSpeakerAsync(speaker, result);
                        break;
                    case SpeakerAction.Merge:
                        await MergeWithExistingSpeakerAsync(speaker, result);
                        break;
                    case SpeakerAction.Skip:
                        result.SpeakersSkipped++;
                        await LogImportEventAsync(sessionId, ImportEventType.Info, $"Skipped speaker: {speaker.Name}");
                        break;
                }
            }

            session.Status = ImportSessionStatus.Completed;
            session.CompletedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            await LogImportEventAsync(sessionId, ImportEventType.Info, $"Import completed: {result.SpeakersImported} imported, {result.SpeakersUpdated} updated, {result.SpeakersSkipped} skipped");
        }
        catch (Exception ex)
        {
            session.Status = ImportSessionStatus.Failed;
            session.ErrorMessage = ex.Message;
            result.Errors.Add(ex.Message);
            await _context.SaveChangesAsync();
            throw;
        }

        return result;
    }

    private async Task<ImportSpeakerPreview> AnalyzeSpeakerAsync(ImportSpeaker speaker, ImportSession session)
    {
        var preview = new ImportSpeakerPreview
        {
            ImportSpeakerId = speaker.Id,
            Name = speaker.Name,
            Affiliation = speaker.Affiliation,
            Bio = speaker.Bio,
            SessionId = session.Id
        };

        var sensitiveInfo = SensitiveDataFilter.DetectSensitiveData(speaker.Bio ?? "");
        if (sensitiveInfo != null)
        {
            preview.HasSensitiveData = true;
            preview.SensitiveDataType = sensitiveInfo.Type;
            preview.Bio = SensitiveDataFilter.FilterSensitiveData(speaker.Bio ?? "");
        }

        if (SensitiveDataFilter.IsLogisticsLine(speaker.Name ?? "") || SensitiveDataFilter.IsLogisticsLine(speaker.Bio ?? ""))
        {
            preview.IsLogisticsLine = true;
        }

        var matches = await _duplicateDetector.FindMatchesAsync(speaker);
        if (matches.Any())
        {
            var bestMatch = matches.First();
            preview.ConfidenceLevel = bestMatch.ConfidenceLevel;
            preview.ConfidenceScore = bestMatch.ConfidenceScore;
            preview.ExistingSpeakerId = bestMatch.ExistingSpeaker.SpeakerId;
            preview.ExistingSpeakerName = bestMatch.ExistingSpeaker.Name;
            preview.ExistingSpeakerAffiliation = bestMatch.ExistingSpeaker.Affiliation;
            preview.MatchReason = bestMatch.MatchReason;
            preview.Explanation = bestMatch.Explanation;

            if (bestMatch.MatchReason == MatchReason.NicknameMatch)
            {
                preview.SuggestedName = bestMatch.ExistingSpeaker.Name;
            }
        }
        else
        {
            preview.ConfidenceLevel = ConfidenceLevel.None;
            preview.SuggestedName = NicknameMapper.GetCanonicalName(speaker.Name ?? "");
        }

        return preview;
    }

    private List<ImportSpeaker> ParseSpeakers(string text, Guid sessionId)
    {
        return SpeakerParser.Parse(text, sessionId);
    }

    private async Task CreateNewSpeakerAsync(ImportSpeaker speaker, ImportResult result)
    {
        var newSpeaker = new Speaker
        {
            Name = speaker.Name,
            Affiliation = speaker.Affiliation,
            Bio = speaker.Bio,
            CreatedAt = DateTime.UtcNow,
            Aliases = new List<SpeakerAlias>(),
            SpeakerEvents = new List<SpeakerEvent>()
        };

        _context.Speakers.Add(newSpeaker);
        await _context.SaveChangesAsync();
        result.SpeakersImported++;
        await LogImportEventAsync(speaker.SessionId, ImportEventType.Info, $"Created new speaker: {newSpeaker.Name} (ID: {newSpeaker.SpeakerId})");
    }

    private async Task UpdateExistingSpeakerAsync(ImportSpeaker speaker, ImportResult result)
    {
        if (speaker.ExistingSpeakerId == null) return;

        var existing = await _context.Speakers.FindAsync(speaker.ExistingSpeakerId);
        if (existing == null) return;

        if (!string.IsNullOrWhiteSpace(speaker.Affiliation) && string.IsNullOrWhiteSpace(existing.Affiliation))
        {
            existing.Affiliation = speaker.Affiliation;
        }

        if (!string.IsNullOrWhiteSpace(speaker.Bio) && string.IsNullOrWhiteSpace(existing.Bio))
        {
            existing.Bio = speaker.Bio;
        }

        existing.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        result.SpeakersUpdated++;
        await LogImportEventAsync(speaker.SessionId, ImportEventType.Info, $"Updated speaker: {existing.Name}");
    }

    private async Task MergeWithExistingSpeakerAsync(ImportSpeaker speaker, ImportResult result)
    {
        if (speaker.ExistingSpeakerId == null) return;

        var existing = await _context.Speakers.FindAsync(speaker.ExistingSpeakerId);
        if (existing == null) return;

        var aliasName = speaker.Name;
        if (!existing.Aliases.Any(a => a.AliasName.ToLower() == aliasName.ToLower()))
        {
            existing.Aliases.Add(new SpeakerAlias
            {
                AliasName = aliasName,
                SourceFile = "Import"
            });
            await _context.SaveChangesAsync();
        }

        result.SpeakersUpdated++;
        await LogImportEventAsync(speaker.SessionId, ImportEventType.Info, $"Merged alias '{aliasName}' into speaker: {existing.Name}");
    }

    private async Task LogImportEventAsync(Guid sessionId, ImportEventType eventType, string message)
    {
        var log = new ImportLog
        {
            SessionId = sessionId,
            EventType = eventType,
            Message = message,
            Timestamp = DateTime.UtcNow
        };

        _context.ImportLogs.Add(log);
        await _context.SaveChangesAsync();
    }
}