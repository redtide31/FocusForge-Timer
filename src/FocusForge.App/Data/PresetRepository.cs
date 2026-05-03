#nullable enable

using FocusForge.App.Models;
using Microsoft.EntityFrameworkCore;

namespace FocusForge.App.Data;

public class PresetRepository
{
    private readonly FocusForgeDbContext _db;

    public PresetRepository(FocusForgeDbContext db)
    {
        _db = db;
    }

    // ── TimerPreset ─────────────────────────────────────────────

    public List<TimerPreset> GetAllTimerPresets() =>
        _db.TimerPresets.OrderBy(p => p.Name).ToList();

    public TimerPreset? GetTimerPresetById(int id) =>
        _db.TimerPresets.Find(id);

    public void AddTimerPreset(TimerPreset preset)
    {
        _db.TimerPresets.Add(preset);
        _db.SaveChanges();
    }

    public void UpdateTimerPreset(TimerPreset preset)
    {
        var existing = _db.TimerPresets.Find(preset.Id);
        if (existing is not null)
        {
            _db.Entry(existing).CurrentValues.SetValues(preset);
            _db.SaveChanges();
        }
    }

    public void DeleteTimerPreset(int id)
    {
        var preset = _db.TimerPresets.Find(id);
        if (preset is not null)
        {
            _db.TimerPresets.Remove(preset);
            _db.SaveChanges();
        }
    }

    // ── StudyPreset ─────────────────────────────────────────────

    public List<StudyPreset> GetAllStudyPresets() =>
        _db.StudyPresets.OrderBy(p => p.Name).ToList();

    public StudyPreset? GetStudyPresetById(int id) =>
        _db.StudyPresets.Find(id);

    public void AddStudyPreset(StudyPreset preset)
    {
        _db.StudyPresets.Add(preset);
        _db.SaveChanges();
    }

    public void UpdateStudyPreset(StudyPreset preset)
    {
        var existing = _db.StudyPresets.Find(preset.Id);
        if (existing is not null)
        {
            _db.Entry(existing).CurrentValues.SetValues(preset);
            _db.SaveChanges();
        }
    }

    public void DeleteStudyPreset(int id)
    {
        var preset = _db.StudyPresets.Find(id);
        if (preset is not null)
        {
            _db.StudyPresets.Remove(preset);
            _db.SaveChanges();
        }
    }

    // ── WorkoutPreset ───────────────────────────────────────────

    public List<WorkoutPreset> GetAllWorkoutPresets() =>
        _db.WorkoutPresets.OrderBy(p => p.Name).ToList();

    public WorkoutPreset? GetWorkoutPresetById(int id) =>
        _db.WorkoutPresets.Find(id);

    public void AddWorkoutPreset(WorkoutPreset preset)
    {
        _db.WorkoutPresets.Add(preset);
        _db.SaveChanges();
    }

    public void UpdateWorkoutPreset(WorkoutPreset preset)
    {
        var existing = _db.WorkoutPresets.Find(preset.Id);
        if (existing is not null)
        {
            _db.Entry(existing).CurrentValues.SetValues(preset);
            _db.SaveChanges();
        }
    }

    public void DeleteWorkoutPreset(int id)
    {
        var preset = _db.WorkoutPresets.Find(id);
        if (preset is not null)
        {
            _db.WorkoutPresets.Remove(preset);
            _db.SaveChanges();
        }
    }

    // ── Seed Defaults ───────────────────────────────────────────

    /// <summary>
    /// Seeds default presets when the tables are empty. Call once at startup
    /// after EnsureCreated.
    /// </summary>
    public void SeedDefaultsIfEmpty()
    {
        bool changed = false;

        if (!_db.TimerPresets.Any())
        {
            _db.TimerPresets.AddRange(
                new TimerPreset
                {
                    Name = "Quick Focus",
                    Minutes = 20,
                    SoundEnabled = true,
                    NotifyEnabled = true,
                    CreatedAt = DateTime.UtcNow,
                },
                new TimerPreset
                {
                    Name = "Stretch Break",
                    Minutes = 5,
                    SoundEnabled = true,
                    NotifyEnabled = true,
                    CreatedAt = DateTime.UtcNow,
                });
            changed = true;
        }

        if (!_db.StudyPresets.Any())
        {
            _db.StudyPresets.Add(new StudyPreset
            {
                Name = "FocusForge Default",
                FocusMinutes = 20,
                ShortBreakMinutes = 5,
                LongBreakMinutes = 15,
                RoundsBeforeLongBreak = 4,
                AutoStartFocus = true,
                AutoStartBreaks = true,
                SoundEnabled = true,
            });
            changed = true;
        }

        if (!_db.WorkoutPresets.Any())
        {
            _db.WorkoutPresets.AddRange(
                new WorkoutPreset
                {
                    Name = "Tabata Classic",
                    WorkoutType = WorkoutType.Tabata,
                    WorkSeconds = 20,
                    RestSeconds = 10,
                    Rounds = 8,
                    Sets = 1,
                    SetRestSeconds = 60,
                    WarmupSeconds = 0,
                    CooldownSeconds = 0,
                },
                new WorkoutPreset
                {
                    Name = "Tempo 3-1-1-0",
                    WorkoutType = WorkoutType.Tempo,
                    ExerciseName = "Tempo Lift",
                    EccentricSeconds = 3,
                    PauseBottomSeconds = 1,
                    ConcentricSeconds = 1,
                    PauseTopSeconds = 0,
                    Reps = 8,
                    TempoSets = 3,
                    TempoRestSeconds = 60,
                });
            changed = true;
        }

        if (changed)
        {
            _db.SaveChanges();
        }
    }
}
