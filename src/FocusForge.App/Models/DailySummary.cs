#nullable enable

namespace FocusForge.App.Models;

public class DailySummary
{
    public DateOnly Date { get; set; }
    public int FocusMinutes { get; set; }
    public int CompletedFocusSessions { get; set; }
    public int TimersCompleted { get; set; }
    public int WorkoutSessionsCompleted { get; set; }
}
