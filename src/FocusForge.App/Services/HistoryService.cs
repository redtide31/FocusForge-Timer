#nullable enable

using FocusForge.App.Data;
using FocusForge.App.Models;

namespace FocusForge.App.Services;

/// <summary>
/// Convenience layer over <see cref="HistoryRepository"/> for recording
/// and querying timer/focus/workout history.
/// </summary>
public class HistoryService
{
    private readonly HistoryRepository _repo;

    public HistoryService(HistoryRepository repo)
    {
        _repo = repo ?? throw new ArgumentNullException(nameof(repo));
    }

    /// <summary>Record a generic (countdown) timer completion.</summary>
    public void RecordTimerCompleted(string name, int durationSeconds)
    {
        _repo.AddEvent(new HistoryEvent
        {
            EventType = HistoryEvent.TypeTimerCompleted,
            EventName = name,
            DurationSeconds = durationSeconds,
            OccurredAt = DateTime.UtcNow,
            Date = DateOnly.FromDateTime(DateTime.Now),
        });
    }

    /// <summary>Record a Pomodoro/study focus block completion.</summary>
    public void RecordFocusCompleted(string? taskLabel, int durationSeconds)
    {
        _repo.AddEvent(new HistoryEvent
        {
            EventType = HistoryEvent.TypeFocusCompleted,
            EventName = taskLabel,
            DurationSeconds = durationSeconds,
            OccurredAt = DateTime.UtcNow,
            Date = DateOnly.FromDateTime(DateTime.Now),
        });
    }

    /// <summary>Record a workout session completion.</summary>
    public void RecordWorkoutCompleted(string name, int durationSeconds)
    {
        _repo.AddEvent(new HistoryEvent
        {
            EventType = HistoryEvent.TypeWorkoutCompleted,
            EventName = name,
            DurationSeconds = durationSeconds,
            OccurredAt = DateTime.UtcNow,
            Date = DateOnly.FromDateTime(DateTime.Now),
        });
    }

    /// <summary>Get a summary of today's activity.</summary>
    public DailySummary GetTodaySummary()
    {
        return _repo.GetDailySummary(DateOnly.FromDateTime(DateTime.Now));
    }

    /// <summary>
    /// Get total focus minutes and workout minutes for the current week
    /// (Monday through Sunday).
    /// </summary>
    public (int TotalFocusMinutes, int TotalWorkoutMinutes) GetWeeklySummary()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        // Calculate Monday of this week
        int daysFromMonday = ((int)today.DayOfWeek + 6) % 7;
        var weekStart = today.AddDays(-daysFromMonday);

        return _repo.GetWeeklySummary(weekStart);
    }
}
