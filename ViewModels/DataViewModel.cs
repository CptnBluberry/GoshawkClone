using Avalonia.Controls;
using Avalonia;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CBE_Speaker_Manager.Models;
using CBE_Speaker_Manager.Services;
using CBE_Speaker_Manager.Services.Import;
using CBE_Speaker_Manager.Views;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace CBE_Speaker_Manager.ViewModels
{
    public partial class DataViewModel : ViewModelBase
    {
        private readonly CBEContext _context;
        private readonly DatabaseExportService _exportService;
        private readonly DatabaseImportService _importDbService;
        private readonly ImportService _importService;
        private Window? _mainWindow;

        [ObservableProperty] private int _totalSpeakers;
        [ObservableProperty] private int _totalEvents;
        [ObservableProperty] private int _totalSessions;
        [ObservableProperty] private int _dataQualityIssues;

        [ObservableProperty] private ObservableCollection<ImportSessionListItem> _importHistory = new();
        [ObservableProperty] private ObservableCollection<SpeakerListItem> _speakers = new();
        [ObservableProperty] private ObservableCollection<SessionListItem> _sessions = new();
        [ObservableProperty] private ObservableCollection<DataQualityIssue> _issues = new();

        [ObservableProperty] private ImportSessionListItem _selectedImportSession;
        [ObservableProperty] private SpeakerListItem _selectedSpeaker;
        [ObservableProperty] private SessionListItem _selectedSession;
        [ObservableProperty] private DataQualityIssue _selectedIssue;

        [ObservableProperty] private string _importFilter = "All";

        [ObservableProperty] private string _statusMessage = "Ready";

        public int ImportSessionCount => ImportHistory.Count;

        [RelayCommand]
        private void OpenJsonImportDialog()
        {
            var dialog = new JsonImportDialog();
            dialog.DataContext = new JsonImportViewModel(dialog);
            var mainWindow = ((Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)App.Current.ApplicationLifetime).MainWindow;
            if (mainWindow != null)
            {
                dialog.ShowDialog(mainWindow);
            }
            else
            {
                dialog.Show();
            }
        }

        [RelayCommand]
        private void OpenMindRouterImportDialog()
        {
            var dialog = new MindRouterImportDialog();
            dialog.DataContext = new MindRouterImportViewModel(dialog);
            var mainWindow = ((Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)App.Current.ApplicationLifetime).MainWindow;
            if (mainWindow != null)
            {
                dialog.ShowDialog(mainWindow);
            }
            else
            {
                dialog.Show();
            }
        }

        public DataViewModel(Window? mainWindow = null)
        {
            _context = new CBEContext();
            _exportService = new DatabaseExportService(_context);
            _importDbService = new DatabaseImportService(_context);
            var readers = new List<IDocumentReader> { new WordDocumentReader(), new PdfDocumentReader() };
            _importService = new ImportService(_context, readers);
            _mainWindow = mainWindow;
            LoadDataAsync();
        }

        public async Task LoadDataAsync()
        {
            try
            {
                StatusMessage = "Loading data...";
                TotalSpeakers = await _context.Speakers.CountAsync();
                TotalEvents = await _context.Events.CountAsync();
                TotalSessions = await _context.Sessions.CountAsync();

                var imports = await _context.ImportSessions.OrderByDescending(i => i.CreatedAt).ToListAsync();
                ImportHistory.Clear();
                foreach (var imp in imports)
                    ImportHistory.Add(new ImportSessionListItem
                    {
                        Id = imp.Id,
                        FileName = imp.FileName ?? "Unknown",
                        FileSize = imp.FileSize,
                        FileType = imp.FileType ?? "Unknown",
                        CreatedAt = imp.CreatedAt,
                        Status = imp.Status,
                        SpeakerCount = imp.ImportSpeakers.Count
                    });

                var speakers = await _context.Speakers.Include(s => s.Aliases).Include(s => s.SpeakerEvents).ToListAsync();
                Speakers.Clear();
                foreach (var s in speakers)
                    Speakers.Add(new SpeakerListItem
                    {
                        SpeakerId = s.SpeakerId,
                        Name = s.Name,
                        Affiliation = s.Affiliation,
                        Bio = s.Bio,
                        AliasCount = s.Aliases.Count,
                        EventCount = s.SpeakerEvents.Count,
                        CreatedAt = s.CreatedAt
                    });

                var sessions = await _context.Sessions.Include(s => s.SessionSpeakers).ToListAsync();
                Sessions.Clear();
                foreach (var s in sessions)
                    Sessions.Add(new SessionListItem
                    {
                        SessionId = s.SessionId,
                        Title = s.Title,
                        StartTime = s.StartTime,
                        EndTime = s.EndTime,
                        Room = s.Room,
                        SpeakerCount = s.SessionSpeakers.Count
                    });

                StatusMessage = $"Data loaded: {TotalSpeakers} speakers, {TotalEvents} events, {TotalSessions} sessions";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error loading data: {ex.Message}";
            }
        }

        [RelayCommand]
        private void EditSpeaker() { }

        [RelayCommand]
        private async Task DeleteSpeakerAsync(SpeakerListItem? item)
        {
            if (item == null)
            {
                StatusMessage = "No speaker selected";
                return;
            }

            try
            {
                using var context = new CBEContext();
                var speaker = await context.Speakers
                    .Include(s => s.Aliases)
                    .Include(s => s.SpeakerEvents)
                    .FirstOrDefaultAsync(s => s.SpeakerId == item.SpeakerId);

                if (speaker == null)
                {
                    StatusMessage = "Speaker not found in database";
                    return;
                }

                var aliasCount = speaker.Aliases?.Count ?? 0;
                var eventCount = speaker.SpeakerEvents?.Count ?? 0;

                StatusMessage = $"Deleting speaker: {speaker.Name}";
                StatusMessage += $"\nFound {aliasCount} alias(es) and {eventCount} event(s).";

                // Delete related data first
                if (speaker.SpeakerEvents != null && speaker.SpeakerEvents.Any())
                {
                    context.SpeakerEvents.RemoveRange(speaker.SpeakerEvents);
                    StatusMessage += $"\nRemoved {eventCount} speaker event(s).";
                }

                if (speaker.Aliases != null && speaker.Aliases.Any())
                {
                    context.SpeakerAliases.RemoveRange(speaker.Aliases);
                    StatusMessage += $"\nRemoved {aliasCount} alias(es).";
                }

                // Remove the speaker
                context.Speakers.Remove(speaker);
                StatusMessage += $"\nMarked speaker for deletion.";

                await context.SaveChangesAsync();
                SelectedSpeaker = null;
                await LoadDataAsync();
                StatusMessage = $"Deleted speaker: {speaker.Name}";
            }
            catch (Exception ex)
            {
                var fullError = $"Error deleting speaker:\n{ex.Message}\n\nFull details:\n{ex}";
                StatusMessage = fullError;
                
                // Show detailed error in a dialog
                var errorDialog = new Avalonia.Controls.Window
                {
                    Title = "Delete Error",
                    Width = 600,
                    Height = 400,
                    WindowStartupLocation = Avalonia.Controls.WindowStartupLocation.CenterOwner,
                    Content = new Avalonia.Controls.TextBox
                    {
                        Text = fullError,
                        IsReadOnly = true,
                        AcceptsReturn = true,
                        TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                        FontFamily = new Avalonia.Media.FontFamily("Consolas"),
                        Margin = new Avalonia.Thickness(10)
                    }
                };
                if (_mainWindow != null)
                {
                    errorDialog.ShowDialog(_mainWindow);
                }
                else
                {
                    errorDialog.Show();
                }
            }
        }

        [RelayCommand]
        private async Task DeleteImportSessionAsync(ImportSessionListItem? item)
        {
            if (item == null)
            {
                StatusMessage = "No import session selected";
                return;
            }

            try
            {
                using var context = new CBEContext();
                var session = await context.ImportSessions
                    .Include(s => s.ImportSpeakers)
                    .FirstOrDefaultAsync(s => s.Id == item.Id);

                if (session == null)
                {
                    StatusMessage = "Import session not found";
                    return;
                }

                context.ImportSessions.Remove(session);
                await context.SaveChangesAsync();
                SelectedImportSession = null;
                await LoadDataAsync();
                StatusMessage = "Import session deleted successfully";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error deleting import: {ex.GetBaseException().Message}";
                System.Diagnostics.Debug.WriteLine(ex);
            }
        }

        [RelayCommand]
        private void RunDataQualityCheck() { }

        [RelayCommand]
        private void FixIssue() { }

        [RelayCommand]
        private async Task RefreshData() => await LoadDataAsync();

        [RelayCommand]
        private void ViewSession()
        {
            if (SelectedSession == null) return;
            StatusMessage = $"Viewing session: {SelectedSession.Title}";
        }

        [RelayCommand]
        private async Task ImportFromFolder()
        {
            try
            {
                if (_mainWindow == null) { StatusMessage = "No window available"; return; }
                var options = new FolderPickerOpenOptions { Title = "Select Folder to Import", AllowMultiple = false };
                var files = await _mainWindow.StorageProvider.OpenFolderPickerAsync(options);
                if (files == null || files.Count == 0) { StatusMessage = "No folder selected"; return; }
                var folderPath = files[0].Path.LocalPath;
                StatusMessage = $"Importing from: {folderPath}";
                var searchFiles = Directory.EnumerateFiles(folderPath, "*.*", SearchOption.AllDirectories).Where(f => new[] { ".docx", ".doc", ".pdf" }.Contains(Path.GetExtension(f).ToLower()));
                int imported = 0, failed = 0;
                foreach (var file in searchFiles)
                {
                    try { await _importService.StartImportAsync(file, "user"); imported++; }
                    catch { failed++; }
                }
                StatusMessage = $"Import complete: {imported} imported, {failed} failed";
                await LoadDataAsync();
            }
            catch (Exception ex) { StatusMessage = $"Import error: {ex.Message}"; }
        }

        [RelayCommand]
        private async Task ExportDatabaseCommand()
        {
            try
            {
                if (_mainWindow == null) { StatusMessage = "No window available"; return; }
                var file = await _mainWindow.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = "Save Database Backup", SuggestedFileName = $"cbe-backup-{DateTime.Now:yyyy-MM-dd}", DefaultExtension = ".db", FileTypeChoices = new[] { new FilePickerFileType("SQLite Database") { Patterns = new[] { "*.db" } } } });
                if (file == null) { StatusMessage = "Export cancelled"; return; }
                await _exportService.ExportDatabaseFileAsync(file.Path.LocalPath);
                StatusMessage = $"Database exported to: {file.Path.LocalPath}";
            }
            catch (Exception ex) { StatusMessage = $"Export error: {ex.Message}"; }
        }

        [RelayCommand]
        private async Task ExportToCsvCommand()
        {
            try
            {
                if (_mainWindow == null) { StatusMessage = "No window available"; return; }
                var options = new FolderPickerOpenOptions { Title = "Select Folder for CSV Export", AllowMultiple = false };
                var files = await _mainWindow.StorageProvider.OpenFolderPickerAsync(options);
                if (files == null || files.Count == 0) { StatusMessage = "No folder selected"; return; }
                var folderPath = files[0].Path.LocalPath;
                var result = await _exportService.ExportToCsvAsync(folderPath);
                StatusMessage = $"CSV exported: {result.FilesExported} files, {result.TotalRecords} records";
            }
            catch (Exception ex) { StatusMessage = $"Export error: {ex.Message}"; }
        }

        [RelayCommand]
        private async Task ImportDatabaseCommand()
        {
            try
            {
                if (_mainWindow == null) { StatusMessage = "No window available"; return; }
                
                // Show warning dialog
                var confirm = await MessageBoxAsync(
                    "WARNING: This will REPLACE your entire current database with the backup file.\n\n" +
                    "A backup of your current database will be created automatically.\n\n" +
                    "Do you want to continue?"
                );
                
                if (!confirm) return;
                
                // Select database file to import
                var options = new FolderPickerOpenOptions 
                { 
                    Title = "Select Database Backup to Import", 
                    AllowMultiple = false 
                };
                
                var files = await _mainWindow.StorageProvider.OpenFolderPickerAsync(options);
                if (files == null || files.Count == 0) { StatusMessage = "Import cancelled"; return; }
                
                var sourcePath = files[0].Path.LocalPath;
                
                // Import the database
                StatusMessage = "Importing database...";
                var result = await _importDbService.ImportDatabaseFileAsync(sourcePath, createBackup: true);
                
                if (result.Success)
                {
                    StatusMessage = result.Message;
                    if (!string.IsNullOrEmpty(result.BackupPath))
                    {
                        StatusMessage += $"\nBackup saved at: {result.BackupPath}";
                    }
                    await LoadDataAsync();
                }
                else
                {
                    StatusMessage = result.Error;
                    await MessageBoxAsync(result.Error, "Import Error");
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Import error: {ex.Message}";
                await MessageBoxAsync(ex.Message, "Import Error");
            }
        }

        private async Task<bool> MessageBoxAsync(string message, string title = "Message")
        {
            if (_mainWindow == null) return false;
            
            var dialog = new Avalonia.Controls.Window
            {
                Title = title,
                Width = 450,
                Height = 250,
                WindowStartupLocation = Avalonia.Controls.WindowStartupLocation.CenterOwner,
                Content = new Avalonia.Controls.StackPanel
                {
                    Margin = new Avalonia.Thickness(20),
                    Spacing = 15,
                    Children =
                    {
                        new Avalonia.Controls.TextBlock
                        {
                            Text = message,
                            TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                            FontSize = 14
                        },
                        new Avalonia.Controls.Button
                        {
                            Content = "OK",
                            Width = 100,
                            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                            Margin = new Avalonia.Thickness(0, 20, 0, 0)
                        }
                    }
                }
            };
            
            var tcs = new TaskCompletionSource<bool>();
            var okButton = dialog.FindControl<Avalonia.Controls.Button>("OK");
            okButton.Click += (s, e) => { dialog.Close(); tcs.TrySetResult(true); };
            
            await dialog.ShowDialog(_mainWindow);
            return await tcs.Task;
        }

        public void Dispose() => _context.Dispose();
    }
}

