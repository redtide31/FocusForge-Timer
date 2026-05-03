#nullable enable

using FocusForge.App.Models;
using Microsoft.EntityFrameworkCore;

namespace FocusForge.App.Data;

public class HistoryRepository
{
    private readonly FocusForgeDbContext _db;

    public HistoryRepository(FocusForgeDbContext db)
    {
        _db = db;
    }

    public void AddEvent(HistoryEvent historyEvent)
    {
        _db.HistoryEvents.Add(historyEvent);
        _db.SaveChanges();
    }

    public List<HistoryEvent> GetEventsForDate(DateOnly date)
    {
        return _db.HistoryEvents
            .Where(e => e.Date == date)
            .OrderBy(e => e.OccurredAt)
            .ToList();
    }

    public List<HistoryEvent> GetEventsForDateRange(DateOnly start, DateOnly end)
    {
        return _db.HistoryEvents
            .Where(e => e.Date >= start && e.Date <= end)
            .OrderBy(e => e.OccurredAt)
            .ToList();
    }

    /// <summary>
    /// Computes a daily summary from the history events for the given date.
    /// </summary>
    public DailySummary GetDailySummary(DateOnly date)
    {
        var events = GetEventsForDate(date);

        return new DailySummary
        {
            Date = date,
            FocusMinutes = events
                .Where(e => e.EventType == HistoryEvent.TypeFocusCompleted)
                .Sum(e => (e.DurationSeconds ?? 0) / 60),
            CompletedFocusSessions = events
                .Count(e => e.EventType == HistoryEvent.TypeFocusCompleted),
            TimersCompleted = events
                .Count(e => e.EventType == HistoryEvent.TypeTimerCompleted),
            WorkoutSessionsCompleted = events
                .Count(e => e.EventType == HistoryEvent.TypeWorkoutCompleted),
        };
    }

    /// <summary>
    /// Returns total focus minutes and total workout minutes for the week
    /// starting on <paramref name="weekStart"/>.
    /// </summary>
    public (int TotalFocusMinutes, int TotalWorkoutMinutes) GetWeeklySummary(DateOnly weekStart)
    {
        var weekEnd = weekStart.AddDays(6);
        var events = GetEventsForDateRange(weekStart, weekEnd);

        int focusMinutes = events
            .Where(e => e.EventType == HistoryEvent.TypeFocusCompleted)
            .Sum(e => (e.DurationSeconds ?? 0) / 60);

        int workoutMinutes = events
            .Where(e => e.EventType == HistoryEvent.TypeWorkoutCompleted)
            .Sum(e => (e.DurationSeconds ?? 0) / 60);

        return (focusMinutes, workoutMinutes);
    }
}
