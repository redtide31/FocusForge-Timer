#nullable enable

namespace FocusForge.App.Models;

public class WorkoutPreset
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public WorkoutType WorkoutType { get; set; }

    // Common
    public int WarmupSeconds { get; set; }
    public int CooldownSeconds { get; set; }

    // Tabata
    public int WorkSeconds { get; set; } = 20;
    public int RestSeconds { get; set; } = 10;
    public int Rounds { get; set; } = 8;
    public int Sets { get; set; } = 1;
    public int SetRestSeconds { get; set; } = 60;

    // Tempo
    public int EccentricSeconds { get; set; }
    public int PauseBottomSeconds { get; set; }
    public int ConcentricSeconds { get; set; }
    public int PauseTopSeconds { get; set; }
    public string? ExerciseName { get; set; }
    public int Reps { get; set; }
    public int TempoSets { get; set; }
    public int TempoRestSeconds { get; set; }
}
