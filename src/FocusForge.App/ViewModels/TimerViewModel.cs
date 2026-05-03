#nullable enable

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FocusForge.App.Data;
using FocusForge.App.Models;
using FocusForge.App.Services;
using FocusForge.App.Webhooks;

namespace FocusForge.App.ViewModels;

/// <summary>
/// ViewModel for the general-purpose countdown timer page.
/// Wraps <see cref="TimerEngine"/> and exposes preset management,
/// natural-language duration input, and completion side-effects
/// (notification, webhook, history).
/// </summary>
public partial class TimerViewModel : ObservableObject, IDisposable
{
    private readonly PresetRepository _presetRepo;
    private readonly SettingsRepository _settingsRepo;
    private readonly NotificationService _notification;
    private readonly HistoryService _history;
    private readonly Func<WebhookService?> _webhookFactory;

    private TimerEngine? _engine;

    public TimerViewModel(
        PresetRepository presetRepo,
        SettingsRepository settingsRepo,
        NotificationService notification,
        HistoryService history,
        Func<WebhookService?> webhookFactory)
    {
        _presetRepo = presetRepo ?? throw new ArgumentNullException(nameof(presetRepo));
        _settingsRepo = settingsRepo ?? throw new ArgumentNullException(nameof(settingsRepo));
        _notification = notification ?? throw new ArgumentNullException(nameof(notification));
        _history = history ?? throw new ArgumentNullException(nameof(history));
        _webhookFactory = webhookFactory;

        LoadPresets();
    }

    // ── Observable properties ───────────────────────────────────────────

    public ObservableCollection<TimerPreset> Presets { get; } = new();

    [ObservableProperty]
    private TimerPreset? selectedPreset;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string durationInput = string.Empty;

    [ObservableProperty]
    private string? notes;

    [ObservableProperty]
    private bool webhookEnabled;

    [ObservableProperty]
    private TimeSpan? parsedDuration;

    [ObservableProperty]
    private string remainingDisplay = "00:00";

    [ObservableProperty]
    private TimerState state = TimerState.Idle;

    [ObservableProperty]
    private double progress;

    // ── Partial property-change hooks ───────────────────────────────────

    partial void OnDurationInputChanged(string value)
    {
        ParsedDuration = DurationParser.Parse(value);
        StartCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedPresetChanged(TimerPreset? value)
    {
        if (value is null) return;
        LoadPresetCommand.Execute(value);
    }

    // ── Commands ────────────────────────────────────────────────────────

    [RelayCommand(CanExecute = nameof(CanStart))]
    private void Start()
    {
        if (ParsedDuration is null || ParsedDuration.Value <= TimeSpan.Zero)
            return;

        DisposeEngine();

        _engine = new TimerEngine();
        _engine.Tick += OnTick;
        _engine.Completed += OnCompleted;
        _engine.StateChanged += OnEngineStateChanged;

        _engine.Start(ParsedDuration.Value);
    }

    private bool CanStart() =>
        (State == TimerState.Idle || State == TimerState.Completed)
        && ParsedDuration is not null && ParsedDuration.Value > TimeSpan.Zero;

    [RelayCommand(CanExecute = nameof(CanPause))]
    private void Pause() => _engine?.Pause();

    private bool CanPause() => State == TimerState.Running;

    [RelayCommand(CanExecute = nameof(CanResume))]
    private void Resume() => _engine?.Resume();

    private bool CanResume() => State == TimerState.Paused;

    [RelayCommand]
    private void Reset()
    {
        _engine?.Reset();
        RemainingDisplay = FormatTimeSpan(_engine?.TotalDuration ?? TimeSpan.Zero);
        Progress = 0;
    }

    [RelayCommand]
    private void Stop()
    {
        _engine?.Stop();
        RemainingDisplay = "00:00";
        Progress = 0;
    }

    [RelayCommand]
    private void SavePreset()
    {
        if (ParsedDuration is null) return;

        var preset = new TimerPreset
        {
            Name = string.IsNullOrWhiteSpace(Name) ? "Untitled" : Name,
            Hours = (int)ParsedDuration.Value.TotalHours,
            Minutes = ParsedDuration.Value.Minutes,
            Seconds = ParsedDuration.Value.Seconds,
            Notes = Notes,
            SoundEnabled = true,
            NotifyEnabled = true,
            WebhookEnabled = WebhookEnabled,
            CreatedAt = DateTime.UtcNow,
        };

        _presetRepo.AddTimerPreset(preset);
        LoadPresets();
    }

    [RelayCommand]
    private void DeletePreset(TimerPreset? preset)
    {
        if (preset is null) return;
        _presetRepo.DeleteTimerPreset(preset.Id);
        LoadPresets();

        if (SelectedPreset?.Id == preset.Id)
            SelectedPreset = null;
    }

    [RelayCommand]
    private void LoadPreset(TimerPreset? preset)
    {
        if (preset is null) return;

        Name = preset.Name;
        Notes = preset.Notes;
        WebhookEnabled = preset.WebhookEnabled;

        var ts = new TimeSpan(preset.Hours, preset.Minutes, preset.Seconds);
        DurationInput = FormatTimeSpan(ts);
        ParsedDuration = ts;
    }

    // ── Engine event handlers ───────────────────────────────────────────

    private void OnTick(TimeSpan remaining)
    {
        App.Current.Dispatcher.BeginInvoke(() =>
        {
            RemainingDisplay = FormatTimeSpan(remaining);

            var total = _engine?.TotalDuration ?? TimeSpan.FromSeconds(1);
            Progress = total.TotalSeconds > 0
                ? 1.0 - (remaining.TotalSeconds / total.TotalSeconds)
                : 0;
        });
    }

    private void OnEngineStateChanged(TimerState newState)
    {
        App.Current.Dispatcher.BeginInvoke(() =>
        {
            State = newState;
            StartCommand.NotifyCanExecuteChanged();
            PauseCommand.NotifyCanExecuteChanged();
            ResumeCommand.NotifyCanExecuteChanged();
        });
    }

    private void OnCompleted()
    {
        App.Current.Dispatcher.BeginInvoke(() =>
        {
            RemainingDisplay = "00:00";
            Progress = 1.0;

            _notification.ShowNotification("Timer Complete",
                $"{(string.IsNullOrWhiteSpace(Name) ? "Countdown" : Name)} has finished!");

            var total = _engine?.TotalDuration ?? TimeSpan.Zero;
            _history.RecordTimerCompleted(
                string.IsNullOrWhiteSpace(Name) ? "Countdown" : Name,
                (int)total.TotalSeconds);

            FireWebhookAsync("timer.completed", (int)total.TotalSeconds);
        });
    }

    // ── Helpers ─────────────────────────────────────────────────────────

    private void LoadPresets()
    {
        Presets.Clear();
        foreach (var p in _presetRepo.GetAllTimerPresets())
            Presets.Add(p);

        SelectedPreset ??= Presets.FirstOrDefault();
    }

    private async void FireWebhookAsync(string eventName, int durationSeconds)
    {
        var settings = _settingsRepo.GetSettings();
        if (!settings.WebhooksEnabled || !WebhookEnabled) return;

        var webhook = _webhookFactory();
        if (webhook is null) return;

        await webhook.SendAsync(new WebhookEvent
        {
            Event = eventName,
            TimestampUtc = DateTime.UtcNow,
            TimerName = string.IsNullOrWhiteSpace(Name) ? "Countdown" : Name,
            DurationSeconds = durationSeconds,
        });
    }

    private static string FormatTimeSpan(TimeSpan ts)
    {
        return ts.TotalHours >= 1
            ? $"{(int)ts.TotalHours}:{ts.Minutes:D2}:{ts.Seconds:D2}"
            : $"{ts.Minutes:D2}:{ts.Seconds:D2}";
    }

    private void DisposeEngine()
    {
        if (_engine is not null)
        {
            _engine.Tick -= OnTick;
            _engine.Completed -= OnCompleted;
            _engine.StateChanged -= OnEngineStateChanged;
            _engine.Dispose();
            _engine = null;
        }
    }

    public void Dispose()
    {
        DisposeEngine();
    }
}
