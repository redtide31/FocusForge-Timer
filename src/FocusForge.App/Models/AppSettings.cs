#nullable enable

namespace FocusForge.App.Models;

public class AppSettings
{
    public int Id { get; set; } = 1;
    public ThemeMode ThemeMode { get; set; } = ThemeMode.System;
    public bool Use24HourFormat { get; set; }
    public bool ShowSeconds { get; set; }
    public bool WebhooksEnabled { get; set; }
    public string? DefaultWebhookUrl { get; set; }
    public byte[]? WebhookSecretEncrypted { get; set; }
    public bool AllowPrivateIpWebhooks { get; set; }
    public int SoundVolume { get; set; } = 70;
    public bool MinimizeToTray { get; set; }
    public bool AlwaysOnTop { get; set; }
}
