using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CBE_Speaker_Manager.Models;
using CBE_Speaker_Manager.Services;
using Microsoft.EntityFrameworkCore;

namespace CBE_Speaker_Manager.ViewModels;

public partial class MindRouterImportViewModel : ObservableObject
{
    private readonly Window _dialog;
    private readonly CBEContext _context;
    
    [ObservableProperty] private string _selectedFolderPath = string.Empty;
    [ObservableProperty] private string _statusMessage = "Ready";
    [ObservableProperty] private bool _isProcessing;

    public MindRouterImportViewModel(Window dialog) 
    { 
        _dialog = dialog; 
        _context = new CBEContext();
    }

    [RelayCommand]
    private async Task OpenFolderPicker()
    {
        if (_dialog is not Window window) return;
        
        var topLevel = window.StorageProvider;
        var folders = await topLevel.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Select Document Folder",
            AllowMultiple = false
        });

        if (folders.Count > 0)
        {
            SelectedFolderPath = folders[0].Path.LocalPath;
            StatusMessage = "Folder selected! Click 'Process Documents' to start AI extraction.";
        }
    }

    [RelayCommand]
    private async Task ProcessDocuments()
    {
        if (string.IsNullOrWhiteSpace(SelectedFolderPath) || !Directory.Exists(SelectedFolderPath))
        {
            StatusMessage = "Please enter a valid folder path";
            return;
        }

        IsProcessing = true;
        StatusMessage = "Processing documents with MindRouter AI...";

        try
        {
            var service = new MindRouterService();
            var docFiles = Directory.EnumerateFiles(SelectedFolderPath, "*.*", SearchOption.TopDirectoryOnly)
                .Where(f => new[] { ".docx", ".doc", ".pdf", ".txt" }.Contains(Path.GetExtension(f).ToLower()))
                .ToList();

            if (docFiles.Count == 0)
            {
                StatusMessage = "No documents found in folder (.docx, .doc, .pdf, .txt)";
                IsProcessing = false;
                return;
            }

            int importedSpeakers = 0;
            int importedSessions = 0;

            foreach (var docFile in docFiles)
            {
                StatusMessage = $"Processing: {Path.GetFileName(docFile)}...";
                var extractedData = await service.ProcessDocumentAsync(docFile);

                // Import speakers
                foreach (var s in extractedData.Speakers)
                {
                    try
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
                    catch (Exception ex)
                    {
                        StatusMessage = $"Error saving speaker '{s.Name}': {ex.Message}";
                        // Continue with next speaker
                    }
                }

                // Import sessions
                foreach (var ses in extractedData.Sessions)
                {
                    try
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
                    catch (Exception ex)
                    {
                        StatusMessage = $"Error saving session '{ses.Title}': {ex.Message}";
                        // Continue with next session
                    }
                }
            }

            StatusMessage = $"MindRouter processed: {importedSpeakers} speakers and {importedSessions} sessions imported";
            await Task.Delay(3000);
            _dialog.Close();
        }
        catch (Exception ex)
        {
            var fullMessage = $"Error: {ex.Message}\n\nFull stack trace:\n{ex}";
            StatusMessage = fullMessage;
            // Show full error in a text box for copying
            var errorDialog = new Avalonia.Controls.Window
            {
                Title = "MindRouter Error - Copy for Debugging",
                Width = 800,
                Height = 600,
                WindowStartupLocation = Avalonia.Controls.WindowStartupLocation.CenterOwner,
                Content = new Avalonia.Controls.TextBox
                {
                    Text = fullMessage,
                    IsReadOnly = true,
                    AcceptsReturn = true,
                    TextWrapping = TextWrapping.Wrap,
                    FontFamily = new Avalonia.Media.FontFamily("Consolas"),
                    Margin = new Avalonia.Thickness(10)
                }
            };
            if (_dialog is Window parentWindow)
            {
                errorDialog.ShowDialog(parentWindow);
            }
            else
            {
                errorDialog.Show();
            }
        }
        finally
        {
            IsProcessing = false;
        }
    }

    [RelayCommand]
    private void CloseDialog() => _dialog.Close();
}