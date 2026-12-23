using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia;
using Avalonia.Layout;
using CBE_Speaker_Manager.ViewModels;
using CBE_Speaker_Manager.Views;
using CBE_Speaker_Manager.Helpers;
using System;
using System.ComponentModel;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.EntityFrameworkCore;

namespace CBE_Speaker_Manager.Views;

public partial class EventView : UserControl
{
    public EventView()
    {
        InitializeComponent();
        
        // Set DataContext explicitly
        if (DataContext == null)
        {
            DataContext = new EventViewModel();
        }
        
        UpdateView();
        
        System.Diagnostics.Debug.WriteLine($"EventView initialized. DataContext type: {DataContext?.GetType().Name}");
        
        // Wire up click handlers directly
        NewEventButton.Click += (s, e) =>
        {
            System.Diagnostics.Debug.WriteLine($"NewEventButton clicked. DataContext: {DataContext?.GetType().Name}");
            if (DataContext is EventViewModel vm)
            {
                System.Diagnostics.Debug.WriteLine("Executing ShowNewEventCommand");
                vm.ShowNewEventCommand.Execute(null);
                System.Diagnostics.Debug.WriteLine($"After execute - ShowNewEventForm: {vm.ShowNewEventForm}");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("ERROR: DataContext is not EventViewModel!");
            }
        };
        
        // Import Speakers Button - disabled, use JSON import in Data view
        /*
        ImportSpeakersButton.Click += (s, e) =>
        {
            System.Diagnostics.Debug.WriteLine("ImportSpeakersButton clicked");
            
            // Create the import view with its own ViewModel
            var importView = new ImportView();
            
            // Open ImportView as a window
            var importWindow = new Window
            {
                Title = "Import Speakers",
                Width = 1000,
                Height = 700,
                Content = importView
            };
            importWindow.Show();
        };
        */
        
        SaveEventButton.Click += (s, e) =>
        {
            System.Diagnostics.Debug.WriteLine($"SaveEventButton clicked. DataContext: {DataContext?.GetType().Name}");
            if (DataContext is EventViewModel vm)
            {
                vm.SaveNewEventCommand.Execute(null);
            }
        };
        
        CancelButton.Click += (s, e) =>
        {
            System.Diagnostics.Debug.WriteLine($"CancelButton clicked");
            if (DataContext is EventViewModel vm)
            {
                vm.CancelNewEventCommand.Execute(null);
            }
        };
        
        DeleteEventButton.Click += (s, e) =>
        {
            System.Diagnostics.Debug.WriteLine($"DeleteEventButton clicked");
            if (DataContext is EventViewModel vm)
            {
                vm.DeleteEventCommand.Execute(null);
            }
        };
        
        ManageProgramsButton.Click += (s, e) =>
        {
            System.Diagnostics.Debug.WriteLine($"ManageProgramsButton clicked");
            var dialog = new ProgramsDialog();
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel is Window parent)
            {
                dialog.ShowDialog(parent);
                // Refresh programs list after dialog closes
                if (DataContext is EventViewModel vm)
                {
                    vm.RefreshPrograms();
                }
            }
            else
            {
                dialog.Show();
                // Refresh programs list after dialog closes
                if (DataContext is EventViewModel vm2)
                {
                    vm2.RefreshPrograms();
                }
            }
        };
        
        // Session management button
        AddSessionButton.Click += (s, e) =>
        {
            System.Diagnostics.Debug.WriteLine($"AddSessionButton clicked");
            if (DataContext is EventViewModel vm && vm.SelectedEvent != null)
            {
                // Get the database context from the ViewModel
                var context = new Models.CBEContext();
                
                // Create the ViewModel
                var sessionDialogVm = new SessionDialogViewModel(context, eventId: vm.SelectedEvent.EventId);
                
                // Create and show the session dialog
                var sessionDialog = new SessionDialog(sessionDialogVm);
                
                // Get the parent window
                var window = TopLevel.GetTopLevel(this) as Avalonia.Controls.Window;
                
                // Subscribe to the RequestClose event to close the dialog
                sessionDialogVm.RequestClose += (sender, shouldSave) =>
                {
                    if (shouldSave)
                    {
                        // Reload the event from database to get fresh sessions
                        var eventId = vm.SelectedEvent.EventId;
                        var freshEvent = context.Events
                            .Include(e => e.Sessions)
                                .ThenInclude(s => s.SessionSpeakers)
                                    .ThenInclude(ss => ss.Speaker)
                            .Include(e => e.SpeakerEvents)
                                .ThenInclude(se => se.Speaker)
                            .FirstOrDefault(e => e.EventId == eventId);
                        
                        if (freshEvent != null)
                        {
                            vm.SelectedEvent = freshEvent;
                        }
                        
                        vm.LoadSessions();
                        if (vm.SelectedEvent != null)
                        {
                            vm.StatusMessage = $"Sessions updated for {vm.SelectedEvent.ProgramName}";
                        }
                    }
                    sessionDialog.Close();
                    context.Dispose(); // Clean up the context
                };
                
                // Show dialog
                if (window != null)
                {
                    sessionDialog.ShowDialog(window);
                }
                else
                {
                    sessionDialog.Show();
                }
            }
            else
            {
                if (DataContext is EventViewModel vm2)
                {
                    vm2.StatusMessage = "Please select an event first";
                }
            }
        };
        
        // Toggle calendar view button
        ToggleViewButton.Click += (s, e) =>
        {
            if (DataContext is EventViewModel vm)
            {
                bool isListView = SessionsListPanel.IsVisible;
                SessionsListPanel.IsVisible = !isListView;
                CalendarGridViewPanel.IsVisible = isListView;
                DayTabsScrollViewer.IsVisible = !isListView;
                WeekNavigationPanel.IsVisible = isListView; // Show week nav in calendar view
                CurrentViewText.Text = isListView ? "Calendar View" : "List View";
                ToggleViewButton.Content = isListView ? "📋 List" : "📅 Calendar";
                
                // Populate calendar grid when switching to calendar view
                if (isListView)
                {
                    PopulateCalendarGrid(vm);
                }
                
                // Update week date text
                UpdateWeekDateText(vm);
            }
        };
        
        // Week navigation buttons
        PreviousWeekButton.Click += (s, e) =>
        {
            if (DataContext is EventViewModel vm)
            {
                vm.PreviousWeekCommand.Execute(null);
                UpdateWeekDateText(vm);
                if (CalendarGridViewPanel.IsVisible)
                {
                    PopulateCalendarGrid(vm);
                }
            }
        };
        
        NextWeekButton.Click += (s, e) =>
        {
            if (DataContext is EventViewModel vm)
            {
                vm.NextWeekCommand.Execute(null);
                UpdateWeekDateText(vm);
                if (CalendarGridViewPanel.IsVisible)
                {
                    PopulateCalendarGrid(vm);
                }
            }
        };
        
        // Export PDF button
        ExportPdfButton.Click += (s, e) =>
        {
            if (DataContext is EventViewModel vm)
            {
                vm.ExportScheduleToPdfCommand.Execute(null);
            }
        };
        
        // Import button handler removed - use new JSON import in DataView
        if (DataContext is EventViewModel vm)
        {
            vm.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(EventViewModel.ShowNewEventForm) ||
                    e.PropertyName == nameof(EventViewModel.IsEventListSelected) ||
                    e.PropertyName == nameof(EventViewModel.SelectedEvent))
                {
                    UpdateView();
                    // Initialize calendar days when a new event is selected
                    if (e.PropertyName == nameof(EventViewModel.SelectedEvent) && vm.SelectedEvent != null)
                    {
                        vm.UpdateCalendarDays();
                    }
                }
            };
        }
        
        // Wire up Session Edit button click handler
        // Note: This is handled in the DataTemplate, so we need to use a different approach
        // The Click handler will be found by name in the XAML
    }
    
    private void OnSessionEditClicked(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not EventViewModel vm)
        {
            return;
        }
        
        // Get the session from the DataContext of the button's parent Border
        if (sender is Avalonia.Controls.Button button)
        {
            var sessionVm = button.DataContext as SessionViewModel;
            
            if (sessionVm == null)
            {
                return;
            }
            
            if (vm.SelectedEvent == null)
            {
                vm.StatusMessage = "No event selected";
                return;
            }
            
            // Get the database context
            var context = new Models.CBEContext();
            
            // Load the actual session entity from database
            var sessionEntity = context.Sessions
                .Include(s => s.SessionSpeakers)
                    .ThenInclude(ss => ss.Speaker)
                .FirstOrDefault(s => s.SessionId == sessionVm.SessionId);
            
            if (sessionEntity != null)
            {
                // Create the dialog with the existing session for editing
                var sessionDialogVm = new SessionDialogViewModel(context, vm.SelectedEvent.EventId, sessionEntity);
                var sessionDialog = new SessionDialog(sessionDialogVm);
                
                var window = TopLevel.GetTopLevel(this) as Avalonia.Controls.Window;
                
                sessionDialogVm.RequestClose += (sender, shouldSave) =>
                {
                    if (shouldSave)
                    {
                        // Reload the event from database to get fresh sessions
                        var eventId = vm.SelectedEvent.EventId;
                        var freshEvent = context.Events
                            .Include(e => e.Sessions)
                                .ThenInclude(s => s.SessionSpeakers)
                                    .ThenInclude(ss => ss.Speaker)
                            .Include(e => e.SpeakerEvents)
                                .ThenInclude(se => se.Speaker)
                            .FirstOrDefault(e => e.EventId == eventId);
                        
                        if (freshEvent != null)
                        {
                            vm.SelectedEvent = freshEvent;
                        }
                        
                        // Reload sessions to show updated data
                        vm.LoadSessions();
                        vm.StatusMessage = $"Session updated: {sessionEntity.Title}";
                    }
                    sessionDialog.Close();
                    context.Dispose();
                };
                
                if (window != null)
                {
                    sessionDialog.ShowDialog(window);
                }
                else
                {
                    sessionDialog.Show();
                }
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"Session not found in database: {sessionVm.SessionId}");
                vm.StatusMessage = "Session not found";
            }
        }
    }
    
    private void UpdateView()
    {
        if (DataContext is not EventViewModel vm) return;
        
        if (vm.ShowNewEventForm)
        {
            NewEventForm.IsVisible = true;
            EventDetailView.IsVisible = false;
            EmptyState.IsVisible = false;
        }
        else if (vm.IsEventListSelected && vm.SelectedEvent != null)
        {
            NewEventForm.IsVisible = false;
            EventDetailView.IsVisible = true;
            EmptyState.IsVisible = false;
        }
        else
        {
            NewEventForm.IsVisible = false;
            EventDetailView.IsVisible = false;
            EmptyState.IsVisible = true;
        }
    }
    
    private void UpdateWeekDateText(EventViewModel vm)
    {
        var weekStart = vm.CalendarStartDate.ToDateTime(TimeOnly.MinValue);
        var weekEnd = weekStart.AddDays(6);
        WeekDateText.Text = $"Week of {weekStart.ToString("MMM d")} - {weekEnd.ToString("MMM d, yyyy")}";
    }
    
    private void PopulateCalendarGrid(EventViewModel vm)
    {
        // Clear existing grid children except the time axis
        var childrenToRemove = CalendarGrid.Children
            .Where(c => c is not Border || ((Border)c).DataContext != null)
            .ToList();
        foreach (var child in childrenToRemove)
        {
            CalendarGrid.Children.Remove(child);
        }
        
        // Use the calendar days from the ViewModel (always Sun-Sat order)
        var days = vm.CalendarDays.ToList();
        
        // Update column definitions - always 7 days
        CalendarGrid.ColumnDefinitions.Clear();
        CalendarGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) }); // Time axis
        
        for (int i = 0; i < 7; i++)
        {
            CalendarGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }
        
        // Add day headers with full date info
        for (int i = 0; i < 7; i++)
        {
            var headerBorder = new Border
            {
                Background = new SolidColorBrush(Color.Parse("#1D523D")),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(10, 5),
                Margin = new Thickness(2, 5, 2, 5)
            };
            
            var headerText = new TextBlock
            {
                Text = days[i],
                Foreground = new SolidColorBrush(Color.Parse("#F7F4D5")),
                FontSize = 14,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            };
            
            headerBorder.Child = headerText;
            Grid.SetRow(headerBorder, 0);
            Grid.SetColumn(headerBorder, i + 1);
            CalendarGrid.Children.Add(headerBorder);
        }
        
        // Add session blocks
        foreach (var session in vm.GridSessions)
        {
            // Try to match by SessionDate first, fall back to DayOfWeek for backward compatibility
            int dayIndex = -1;
            
            if (session.SessionDate.HasValue)
            {
                // Match by actual date
                var sessionDate = session.SessionDate.Value;
                var weekStart = vm.CalendarStartDate;
                
                if (sessionDate >= weekStart && sessionDate <= weekStart.AddDays(6))
                {
                    dayIndex = (int)sessionDate.DayOfWeek; // 0=Sunday, 6=Saturday
                }
            }
            else if (!string.IsNullOrEmpty(session.DayOfWeek))
            {
                // Fall back to day-of-week string matching
                var dayName = session.DayOfWeek;
                dayIndex = days.FindIndex(d => d.StartsWith(dayName));
            }
            
            if (dayIndex == -1) 
            {
                System.Diagnostics.Debug.WriteLine($"[Calendar] Skipping session - no matching day: {session.Title}");
                continue;
            }
            
            try
            {
                var sessionBlock = new Border
                {
                    Background = GetSessionTypeColor(session.SessionType),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(8),
                    Margin = new Thickness(4, session.TopPosition, 4, 0),
                    VerticalAlignment = VerticalAlignment.Top,
                    Height = session.Height,
                    DataContext = session
                };
                
                var stackPanel = new StackPanel { Spacing = 4 };
                
                // Time display - use the TimeDisplay property from SessionGridViewModel
                var timeText = new TextBlock
                {
                    Text = session.TimeDisplay,
                    Foreground = new SolidColorBrush(Color.Parse("#0A3323")),
                    FontSize = 10,
                    Margin = new Thickness(0, 0, 0, 2)
                };
                
                var titleText = new TextBlock
                {
                    Text = session.Title ?? "No Title",
                    Foreground = new SolidColorBrush(Color.Parse("#0A3323")),
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap
                };
                
                var speakersText = new TextBlock
                {
                    Text = session.SpeakersDisplay ?? "",
                    Foreground = new SolidColorBrush(Color.Parse("#1D523D")),
                    FontSize = 10,
                    TextWrapping = TextWrapping.Wrap
                };
                
                stackPanel.Children.Add(timeText);
                stackPanel.Children.Add(titleText);
                stackPanel.Children.Add(speakersText);
                
                sessionBlock.Child = stackPanel;
                
                // Make it clickable to edit
                sessionBlock.PointerEntered += (s, e) =>
                {
                    if (s is Border border)
                    {
                        border.Opacity = 0.8;
                    }
                };
                
                sessionBlock.PointerExited += (s, e) =>
                {
                    if (s is Border border)
                    {
                        border.Opacity = 1.0;
                    }
                };
                
                Grid.SetRow(sessionBlock, 1);
                Grid.SetColumn(sessionBlock, dayIndex + 1);
                CalendarGrid.Children.Add(sessionBlock);
                
                System.Diagnostics.Debug.WriteLine($"[Calendar] Successfully added session: {session.Title}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Calendar] ERROR creating session block for '{session.Title}': {ex.Message}");
                System.Diagnostics.Debug.WriteLine(ex.StackTrace);
            }
        }
    }
    
    private IBrush GetSessionTypeColor(string sessionType)
    {
        return sessionType switch
        {
            "Keynote" => new SolidColorBrush(Color.Parse("#4CAF50")),
            "Lecture/Presentation" => new SolidColorBrush(Color.Parse("#2196F3")),
            "Panel Discussion" => new SolidColorBrush(Color.Parse("#FF9800")),
            "Workshop" => new SolidColorBrush(Color.Parse("#9C27B0")),
            "Break" => new SolidColorBrush(Color.Parse("#FFC107")),
            "Lunch" => new SolidColorBrush(Color.Parse("#FF5722")),
            "Dinner" => new SolidColorBrush(Color.Parse("#E91E63")),
            "Tour/Field Trip" => new SolidColorBrush(Color.Parse("#00BCD4")),
            "Networking" => new SolidColorBrush(Color.Parse("#8BC34A")),
            "Orientation" => new SolidColorBrush(Color.Parse("#3F51B5")),
            "Social Event" => new SolidColorBrush(Color.Parse("#E040FB")),
            _ => new SolidColorBrush(Color.Parse("#607D8B"))
        };
    }
    
    private void OnEventItemPointerEntered(object? sender, PointerEventArgs e)
    {
        if (sender is Border border)
        {
            border.Background = Brush.Parse("#2D6B52");
        }
    }
    
    private void OnEventItemPointerExited(object? sender, PointerEventArgs e)
    {
        if (sender is Border border)
        {
            border.Background = Brush.Parse("#1D523D");
        }
    }
    
    private void OnEventItemTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Border border && border.DataContext is EventListItem item)
        {
            var viewModel = DataContext as EventViewModel;
            viewModel?.SelectEventCommand.Execute(item);
        }
    }
}


