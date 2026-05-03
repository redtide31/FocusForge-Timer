#nullable enable

namespace FocusForge.App.Models;

public class HistoryEvent
{
    // Well-known event type constants
    public const string TypeFocusCompleted = "FocusCompleted";
    public const string TypeTimerCompleted = "TimerCompleted";
    public const string TypeWorkoutCompleted = "WorkoutCompleted";

    public int Id { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string? EventName { get; set; }
    public int? DurationSeconds { get; set; }
    public DateTime OccurredAt { get; set; }
    public DateOnly Date { get; set; }
}
