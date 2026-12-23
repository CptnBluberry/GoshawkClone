using Microsoft.EntityFrameworkCore;

namespace CBE_Speaker_Manager.Models;

public class CBEContext : DbContext
{
    public DbSet<Event> Events => Set<Event>();
    public DbSet<CbeProgram> Programs => Set<CbeProgram>();
    public DbSet<Speaker> Speakers => Set<Speaker>();
    public DbSet<SpeakerAlias> SpeakerAliases => Set<SpeakerAlias>();
    public DbSet<SpeakerEvent> SpeakerEvents => Set<SpeakerEvent>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<SessionSpeaker> SessionSpeakers => Set<SessionSpeaker>();
    public DbSet<ImportLog> ImportLogs => Set<ImportLog>();
    public DbSet<ImportSession> ImportSessions => Set<ImportSession>();
    public DbSet<ImportDocument> ImportDocuments => Set<ImportDocument>();
    public DbSet<ImportSpeaker> ImportSpeakers => Set<ImportSpeaker>();
    public DbSet<ImportPreview> ImportPreviews => Set<ImportPreview>();
    public DbSet<ImportAliasRule> ImportAliasRules => Set<ImportAliasRule>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            // Database file will be created in the app\'s data directory
            optionsBuilder.UseSqlite("Data Source=cbe-speaker-archive.db");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configure SpeakerAlias with explicit primary key
        modelBuilder.Entity<SpeakerAlias>()
            .HasKey(sa => sa.AliasId);
            
        modelBuilder.Entity<SpeakerAlias>()
            .HasOne(sa => sa.Speaker)
            .WithMany(s => s.Aliases)
            .HasForeignKey(sa => sa.SpeakerId)
            .OnDelete(DeleteBehavior.Cascade);

        // Configure SpeakerEvent
        modelBuilder.Entity<SpeakerEvent>()
            .HasKey(se => new { se.SpeakerId, se.EventId });
            
        modelBuilder.Entity<SpeakerEvent>()
            .HasOne(se => se.Speaker)
            .WithMany(s => s.SpeakerEvents)
            .HasForeignKey(se => se.SpeakerId);
            
        modelBuilder.Entity<SpeakerEvent>()
            .HasOne(se => se.Event)
            .WithMany(e => e.SpeakerEvents)
            .HasForeignKey(se => se.EventId);

        // Configure SessionSpeaker
        modelBuilder.Entity<SessionSpeaker>()
            .HasKey(ss => new { ss.SessionId, ss.SpeakerId });
            
        modelBuilder.Entity<SessionSpeaker>()
            .HasOne(ss => ss.Session)
            .WithMany(s => s.SessionSpeakers)
            .HasForeignKey(ss => ss.SessionId)
            .OnDelete(DeleteBehavior.Cascade);
            
        modelBuilder.Entity<SessionSpeaker>()
            .HasOne(ss => ss.Speaker)
            .WithMany()
            .HasForeignKey(ss => ss.SpeakerId);

        // Configure Session
        modelBuilder.Entity<Session>()
            .HasOne(s => s.Event)
            .WithMany(e => e.Sessions)
            .HasForeignKey(s => s.EventId)
            .OnDelete(DeleteBehavior.Cascade);
        
        // Configure CbeProgram
        modelBuilder.Entity<CbeProgram>()
            .HasKey(p => p.ProgramId);

        // Configure ImportLog
        modelBuilder.Entity<ImportLog>()
            .HasKey(il => il.Id);
            
        modelBuilder.Entity<ImportLog>()
            .HasIndex(il => il.Timestamp);

        // Configure ImportSession
        modelBuilder.Entity<ImportSession>()
            .HasKey(importSession => importSession.Id);
            
        modelBuilder.Entity<ImportSession>()
            .HasOne(importSession => importSession.Document)
            .WithOne(document => document.ImportSession)
            .HasForeignKey<ImportDocument>(document => document.SessionId);

        modelBuilder.Entity<ImportSession>()
            .HasMany(importSession => importSession.ImportSpeakers)
            .WithOne()
            .HasForeignKey(importSpeaker => importSpeaker.SessionId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ImportSession>()
            .HasMany(importSession => importSession.Logs)
            .WithOne()
            .HasForeignKey(importLog => importLog.SessionId)
            .OnDelete(DeleteBehavior.Cascade);

        // Configure ImportSpeaker
        modelBuilder.Entity<ImportSpeaker>()
            .HasKey(importSpeaker => importSpeaker.Id);

        // Configure ImportDocument
        modelBuilder.Entity<ImportDocument>()
            .HasKey(document => document.Id);

        // Configure ImportPreview
        modelBuilder.Entity<ImportPreview>()
            .HasKey(preview => preview.Id);

        // Configure ImportAliasRule
        modelBuilder.Entity<ImportAliasRule>()
            .HasKey(rule => rule.NewNamePattern);

        // Create indexes for search performance
        modelBuilder.Entity<Speaker>()
            .HasIndex(speaker => speaker.Name);
            
        modelBuilder.Entity<Speaker>()
            .HasIndex(speaker => speaker.Affiliation);
            
        modelBuilder.Entity<SpeakerAlias>()
            .HasIndex(alias => alias.AliasName);
            
        modelBuilder.Entity<Session>()
            .HasIndex(session => session.Title);
            
        modelBuilder.Entity<Event>()
            .HasIndex(@event => new { @event.ProgramName, @event.Year });
            
        modelBuilder.Entity<ImportSpeaker>()
            .HasIndex(importSpeaker => importSpeaker.SessionId);
            
        modelBuilder.Entity<ImportLog>()
            .HasIndex(importLog => importLog.SessionId);
    }
}
