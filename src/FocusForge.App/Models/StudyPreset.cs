#nullable enable

namespace FocusForge.App.Models;

public class StudyPreset
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int FocusMinutes { get; set; } = 20;
    public int ShortBreakMinutes { get; set; } = 5;
    public int LongBreakMinutes { get; set; } = 15;
    public int RoundsBeforeLongBreak { get; set; } = 4;
    public bool AutoStartFocus { get; set; }
    public bool AutoStartBreaks { get; set; }
    public bool SoundEnabled { get; set; }
    public bool WebhookEnabled { get; set; }
}
