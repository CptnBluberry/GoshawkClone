using CommunityToolkit.Mvvm.ComponentModel;
using CBE_Speaker_Manager.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;

namespace CBE_Speaker_Manager.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _greeting = "Welcome to CBE Speaker Manager!";
    
    [ObservableProperty]
    private string _status = "Initializing...";
    
    public MainViewModel()
    {
        InitializeDatabase();
    }
    
    private void InitializeDatabase()
    {
        try
        {
            using var context = new CBEContext();
            
            // Ensure database is created
            context.Database.EnsureCreated();
            
            // Check if we have any data
            var speakerCount = context.Speakers.Count();
            
            if (speakerCount == 0)
            {
                // Add a test speaker
                var testSpeaker = new Speaker
                {
                    Name = "Dick Moore",
                    Affiliation = "Test Energy Corp",
                    Notes = "Test data for Week 6 - demonstrates alias handling",
                    Aliases = 
                    {
                        new SpeakerAlias { AliasName = "Richard Moore" },
                        new SpeakerAlias { AliasName = "R. Moore" },
                        new SpeakerAlias { AliasName = "Dr. Dick Moore" }
                    },
                    SpeakerEvents = 
                    {
                        new SpeakerEvent
                        {
                            Event = new Event
                            {
                                ProgramName = "Energy Executive Course",
                                Year = 2025,
                                Location = "Moscow, ID",
                                StartDate = new DateOnly(2025, 6, 15),
                                EndDate = new DateOnly(2025, 6, 20)
                            },
                            TitleAtEvent = "VP of Operations",
                            AffiliationAtEvent = "Test Energy Corp"
                        },
                        new SpeakerEvent
                        {
                            Event = new Event
                            {
                                ProgramName = "Legislative Energy Horizon Institute",
                                Year = 2024,
                                Location = "Boise, ID"
                            },
                            TitleAtEvent = "Director",
                            AffiliationAtEvent = " Idaho Power Company"
                        }
                    }
                };
                
                context.Speakers.Add(testSpeaker);
                context.SaveChanges();
                
                Status = "Database initialized with test data (1 speaker)";
            }
            else
            {
                Status = $"Database ready ({speakerCount} speakers loaded)";
            }
        }
        catch (Exception ex)
        {
            Status = $"Database error: {ex.Message}";
        }
    }
}
