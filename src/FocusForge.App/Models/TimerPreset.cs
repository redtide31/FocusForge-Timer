#nullable enable

namespace FocusForge.App.Models;

public class TimerPreset
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Hours { get; set; }
    public int Minutes { get; set; }
    public int Seconds { get; set; }
    public string? Notes { get; set; }
    public bool SoundEnabled { get; set; }
    public bool NotifyEnabled { get; set; }
    public bool WebhookEnabled { get; set; }
    public DateTime CreatedAt { get; set; }
}
