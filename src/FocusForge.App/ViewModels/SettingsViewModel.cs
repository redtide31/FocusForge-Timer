#nullable enable

using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FocusForge.App.Data;
using FocusForge.App.Models;
using FocusForge.App.Security;
using FocusForge.App.Webhooks;
using Microsoft.Win32;

namespace FocusForge.App.ViewModels;

/// <summary>
/// ViewModel for the Settings page. Exposes all <see cref="AppSettings"/>
/// fields, webhook configuration, and import/export functionality.
/// </summary>
public partial class SettingsViewModel : ObservableObject
{
    private readonly SettingsRepository _settingsRepo;
    private readonly SecureStorageService _secureStorage;
    private readonly Func<WebhookService?> _webhookFactory;

    /// <summary>
    /// Raised after settings are saved so the shell can call RefreshSettings().
    /// </summary>
    public event Action? SettingsSaved;

    public SettingsViewModel(
        SettingsRepository settingsRepo,
        SecureStorageService secureStorage,
        Func<WebhookService?> webhookFactory)
    {
        _settingsRepo = settingsRepo ?? throw new ArgumentNullException(nameof(settingsRepo));
        _secureStorage = secureStorage ?? throw new ArgumentNullException(nameof(secureStorage));
        _webhookFactory = webhookFactory;

        LoadFromSettings();
    }

    // ── Observable properties ───────────────────────────────────────────

    [ObservableProperty]
    private ThemeMode themeMode;

    [ObservableProperty]
    private bool use24Hour;

    [ObservableProperty]
    private bool showSeconds;

    [ObservableProperty]
    private int soundVolume = 70;

    [ObservableProperty]
    private bool minimizeToTray;

    [ObservableProperty]
    private bool alwaysOnTop;

    [ObservableProperty]
    private string? webhookUrl;

    [ObservableProperty]
    private string? webhookSecret;

    [ObservableProperty]
    private bool webhooksEnabled;

    [ObservableProperty]
    private bool allowPrivateIps;

    [ObservableProperty]
    private string? webhookValidationError;

    [ObservableProperty]
    private string? testWebhookResult;

    [ObservableProperty]
    private string? statusMessage;

    // ── Commands ────────────────────────────────────────────────────────

    [RelayCommand]
    private void Save()
    {
        // Validate webhook URL if webhooks are enabled
        if (WebhooksEnabled && !string.IsNullOrWhiteSpace(WebhookUrl))
        {
            var (isValid, error) = WebhookUrlValidator.ValidateUrl(WebhookUrl, AllowPrivateIps);
            if (!isValid)
            {
                WebhookValidationError = error;
                return;
            }
        }

        WebhookValidationError = null;

        var settings = _settingsRepo.GetSettings();
        settings.ThemeMode = ThemeMode;
        settings.Use24HourFormat = Use24Hour;
        settings.ShowSeconds = ShowSeconds;
        settings.SoundVolume = SoundVolume;
        settings.MinimizeToTray = MinimizeToTray;
        settings.AlwaysOnTop = AlwaysOnTop;
        settings.WebhooksEnabled = WebhooksEnabled;
        settings.DefaultWebhookUrl = WebhookUrl;
        settings.AllowPrivateIpWebhooks = AllowPrivateIps;

        // Encrypt secret if provided; leave existing encrypted value if field is empty
        if (!string.IsNullOrEmpty(WebhookSecret))
        {
            settings.WebhookSecretEncrypted = _secureStorage.EncryptString(WebhookSecret);
        }

        _settingsRepo.SaveSettings(settings);

        // Clear the secret field after saving (don't keep plain text around)
        WebhookSecret = null;
        StatusMessage = "Settings saved.";
        SettingsSaved?.Invoke();
    }

    [RelayCommand]
    private async Task TestWebhook()
    {
        TestWebhookResult = null;

        if (string.IsNullOrWhiteSpace(WebhookUrl))
        {
            TestWebhookResult = "No webhook URL configured.";
            return;
        }

        var (isValid, error) = WebhookUrlValidator.ValidateUrl(WebhookUrl, AllowPrivateIps);
        if (!isValid)
        {
            TestWebhookResult = $"Invalid URL: {error}";
            return;
        }

        TestWebhookResult = "Sending test event...";

        try
        {
            // Decrypt the stored secret (or use the one currently in the field)
            string? secret = WebhookSecret;
            if (string.IsNullOrEmpty(secret))
            {
                var settings = _settingsRepo.GetSettings();
                secret = _secureStorage.DecryptString(settings.WebhookSecretEncrypted);
                if (string.IsNullOrEmpty(secret)) secret = null;
            }

            var service = new WebhookService(WebhookUrl!, secret, AllowPrivateIps);
            var (success, sendError) = await service.SendAsync(new WebhookEvent
            {
                Event = "test.ping",
                TimestampUtc = DateTime.UtcNow,
                Message = "Test event from FocusForge settings.",
            });

            TestWebhookResult = success
                ? "Test event delivered successfully."
                : $"Delivery failed: {sendError}";
        }
        catch (Exception ex)
        {
            TestWebhookResult = $"Error: {ex.Message}";
        }
    }

    [RelayCommand]
    private void ExportSettings()
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "JSON files (*.json)|*.json",
            FileName = "focusforge-settings.json",
            DefaultExt = ".json",
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            var settings = _settingsRepo.GetSettings();
            var exportModel = new SettingsExportModel
            {
                ThemeMode = settings.ThemeMode,
                Use24HourFormat = settings.Use24HourFormat,
                ShowSeconds = settings.ShowSeconds,
                SoundVolume = settings.SoundVolume,
                MinimizeToTray = settings.MinimizeToTray,
                AlwaysOnTop = settings.AlwaysOnTop,
                WebhooksEnabled = settings.WebhooksEnabled,
                DefaultWebhookUrl = settings.DefaultWebhookUrl,
                AllowPrivateIpWebhooks = settings.AllowPrivateIpWebhooks,
                // Secrets are NOT exported
            };

            var json = JsonSerializer.Serialize(exportModel, new JsonSerializerOptions
            {
                WriteIndented = true,
                Converters = { new JsonStringEnumConverter() },
            });

            File.WriteAllText(dialog.FileName, json);
            StatusMessage = $"Settings exported to {dialog.FileName}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Export failed: {ex.Message}";
        }
    }

    [RelayCommand]
    private void ImportSettings()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "JSON files (*.json)|*.json",
            DefaultExt = ".json",
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            var json = File.ReadAllText(dialog.FileName);
            var imported = JsonSerializer.Deserialize<SettingsExportModel>(json, new JsonSerializerOptions
            {
                Converters = { new JsonStringEnumConverter() },
            });

            if (imported is null)
            {
                StatusMessage = "Import failed: could not parse settings file.";
                return;
            }

            // Apply to UI fields
            ThemeMode = imported.ThemeMode;
            Use24Hour = imported.Use24HourFormat;
            ShowSeconds = imported.ShowSeconds;
            SoundVolume = Math.Clamp(imported.SoundVolume, 0, 100);
            MinimizeToTray = imported.MinimizeToTray;
            AlwaysOnTop = imported.AlwaysOnTop;
            WebhooksEnabled = imported.WebhooksEnabled;
            WebhookUrl = imported.DefaultWebhookUrl;
            AllowPrivateIps = imported.AllowPrivateIpWebhooks;

            StatusMessage = "Settings imported. Click Save to apply.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Import failed: {ex.Message}";
        }
    }

    // ── Helpers ─────────────────────────────────────────────────────────

    private void LoadFromSettings()
    {
        var settings = _settingsRepo.GetSettings();

        ThemeMode = settings.ThemeMode;
        Use24Hour = settings.Use24HourFormat;
        ShowSeconds = settings.ShowSeconds;
        SoundVolume = settings.SoundVolume;
        MinimizeToTray = settings.MinimizeToTray;
        AlwaysOnTop = settings.AlwaysOnTop;
        WebhooksEnabled = settings.WebhooksEnabled;
        WebhookUrl = settings.DefaultWebhookUrl;
        AllowPrivateIps = settings.AllowPrivateIpWebhooks;

        // Do not load the secret -- it stays null in the UI until the user types a new one
        WebhookSecret = null;
    }

    // ── Export DTO (no secrets) ─────────────────────────────────────────

    private sealed class SettingsExportModel
    {
        public ThemeMode ThemeMode { get; set; }
        public bool Use24HourFormat { get; set; }
        public bool ShowSeconds { get; set; }
        public int SoundVolume { get; set; }
        public bool MinimizeToTray { get; set; }
        public bool AlwaysOnTop { get; set; }
        public bool WebhooksEnabled { get; set; }
        public string? DefaultWebhookUrl { get; set; }
        public bool AllowPrivateIpWebhooks { get; set; }
    }
}
