#nullable enable

using CommunityToolkit.Mvvm.ComponentModel;

namespace FocusForge.App.Models;

public partial class ActiveTimer : ObservableObject
{
    [ObservableProperty]
    private string presetName = string.Empty;

    [ObservableProperty]
    private TimeSpan totalDuration;

    [ObservableProperty]
    private TimeSpan remaining;

    [ObservableProperty]
    private TimerState state = TimerState.Idle;

    [ObservableProperty]
    private string? notes;

    [ObservableProperty]
    private DateTime? startedAt;
}
