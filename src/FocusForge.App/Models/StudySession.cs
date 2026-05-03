#nullable enable

using CommunityToolkit.Mvvm.ComponentModel;

namespace FocusForge.App.Models;

public partial class StudySession : ObservableObject
{
    [ObservableProperty]
    private string presetName = string.Empty;

    [ObservableProperty]
    private StudySessionState currentState = StudySessionState.Idle;

    [ObservableProperty]
    private int currentRound;

    [ObservableProperty]
    private int totalRounds;

    [ObservableProperty]
    private TimeSpan remaining;

    [ObservableProperty]
    private int focusMinutesToday;

    [ObservableProperty]
    private int completedBlocksToday;

    [ObservableProperty]
    private string? taskLabel;

    [ObservableProperty]
    private DateTime? startedAt;
}
