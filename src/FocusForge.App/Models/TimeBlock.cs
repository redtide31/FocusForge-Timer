#nullable enable

namespace FocusForge.App.Models;

public class TimeBlock
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public TimeBlockCategory Category { get; set; }
    public string? Notes { get; set; }
    public int? NotifyMinutesBefore { get; set; }
    public bool NotifyAtStart { get; set; }
    public bool WebhookEnabled { get; set; }
    public DateOnly Date { get; set; }
    public DateTime CreatedAt { get; set; }
}
