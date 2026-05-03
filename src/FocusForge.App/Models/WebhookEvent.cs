#nullable enable

namespace FocusForge.App.Models;

public class WebhookEvent
{
    public string Event { get; set; } = string.Empty;
    public DateTime TimestampUtc { get; set; }
    public string? TimerName { get; set; }
    public int? DurationSeconds { get; set; }
    public string? Message { get; set; }
}
