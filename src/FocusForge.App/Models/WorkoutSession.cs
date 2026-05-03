#nullable enable

using CommunityToolkit.Mvvm.ComponentModel;

namespace FocusForge.App.Models;

public partial class WorkoutSession : ObservableObject
{
    [ObservableProperty]
    private string presetName = string.Empty;

    [ObservableProperty]
    private WorkoutType workoutType;

    [ObservableProperty]
    private WorkoutPhase currentPhase = WorkoutPhase.Idle;

    [ObservableProperty]
    private int currentRound;

    [ObservableProperty]
    private int totalRounds;

    [ObservableProperty]
    private int currentSet;

    [ObservableProperty]
    private int totalSets;

    [ObservableProperty]
    private int currentRep;

    [ObservableProperty]
    private int totalReps;

    [ObservableProperty]
    private TimeSpan remaining;

    [ObservableProperty]
    private DateTime? startedAt;
}
