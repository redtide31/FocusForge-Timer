#nullable enable

using Microsoft.EntityFrameworkCore;
using FocusForge.App.Models;
using System.IO;

namespace FocusForge.App.Data;

public class FocusForgeDbContext : DbContext
{
    public DbSet<TimerPreset> TimerPresets => Set<TimerPreset>();
    public DbSet<StudyPreset> StudyPresets => Set<StudyPreset>();
    public DbSet<WorkoutPreset> WorkoutPresets => Set<WorkoutPreset>();
    public DbSet<TimeBlock> TimeBlocks => Set<TimeBlock>();
    public DbSet<AppSettings> AppSettings => Set<AppSettings>();
    public DbSet<HistoryEvent> HistoryEvents => Set<HistoryEvent>();

    public FocusForgeDbContext() { }

    public FocusForgeDbContext(DbContextOptions<FocusForgeDbContext> options)
        : base(options) { }

    public static string DatabasePath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FocusForge",
            "focusforge.db");

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            var dir = Path.GetDirectoryName(DatabasePath)!;
            Directory.CreateDirectory(dir);
            optionsBuilder.UseSqlite($"Data Source={DatabasePath}");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AppSettings>().HasData(new AppSettings
        {
            Id = 1,
            ThemeMode = ThemeMode.System,
            Use24HourFormat = false,
            ShowSeconds = false,
            WebhooksEnabled = false,
            AllowPrivateIpWebhooks = false,
            SoundVolume = 70,
            MinimizeToTray = false,
            AlwaysOnTop = false
        });

        modelBuilder.Entity<HistoryEvent>(e =>
        {
            e.HasIndex(h => h.Date);
            e.HasIndex(h => h.OccurredAt);
        });

        modelBuilder.Entity<TimeBlock>(e =>
        {
            e.HasIndex(t => t.Date);
        });
    }

    /// <summary>
    /// Creates the database file and applies the schema if it does not already exist.
    /// Call once at application startup.
    /// </summary>
    public static void EnsureCreated()
    {
        using var context = new FocusForgeDbContext();
        context.Database.EnsureCreated();
    }
}
