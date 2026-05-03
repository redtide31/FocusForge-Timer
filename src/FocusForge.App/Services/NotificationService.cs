#nullable enable

using System.Media;
using System.Windows.Forms;

namespace FocusForge.App.Services;

/// <summary>
/// Thin wrapper around Windows desktop notifications and system sounds.
/// </summary>
public class NotificationService
{
    /// <summary>
    /// Show a native Windows balloon notification from a short-lived tray icon.
    /// </summary>
    public void ShowNotification(string title, string message, string? soundName = null)
    {
        using var icon = new NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Visible = true,
            Text = "FocusForge Timer",
            BalloonTipTitle = title,
            BalloonTipText = message,
            BalloonTipIcon = ToolTipIcon.Info,
        };

        if (!string.Equals(soundName, "none", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(soundName, "silent", StringComparison.OrdinalIgnoreCase))
        {
            PlaySound(soundName ?? "asterisk");
        }

        icon.ShowBalloonTip(4000);
    }

    /// <summary>
    /// Play a brief system sound synchronously.
    /// </summary>
    /// <param name="soundType">
    /// One of: "asterisk", "beep", "exclamation", "hand", "question".
    /// Defaults to "asterisk".
    /// </param>
    public void PlaySound(string soundType = "asterisk")
    {
        var sound = soundType.ToLowerInvariant() switch
        {
            "beep" => SystemSounds.Beep,
            "exclamation" => SystemSounds.Exclamation,
            "hand" => SystemSounds.Hand,
            "question" => SystemSounds.Question,
            _ => SystemSounds.Asterisk,
        };

        sound.Play();
    }
}
