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
/// ViewModel for the Pomodoro / study-session page.
/// Wraps <see cref="StudySessionEngine"/> and exposes preset management,
/// phase tracking, and completion side-effects.
/// </summary>
public partial class StudyViewModel : ObservableObject, IDisposable
{
    private readonly PresetRepository _presetRepo;
    private readonly SettingsRepository _settingsRepo;
    private readonly NotificationService _notification;
    private readonly HistoryService _history;
    private readonly Func<WebhookService?> _webhookFactory;

    private StudySessionEngine? _engine;
    private StudyPreset? _activePreset;

    public StudyViewModel(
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

    public ObservableCollection<StudyPreset> Presets { get; } = new();

    [ObservableProperty]
    private StudyPreset? selectedPreset;

    [ObservableProperty]
    private StudySessionState currentState = StudySessionState.Idle;

    [ObservableProperty]
    private int currentRound;

    [ObservableProperty]
    private int totalRounds;

    [ObservableProperty]
    private string remainingDisplay = "00:00";

    [ObservableProperty]
    private int focusMinutesToday;

    [ObservableProperty]
    private int completedBlocksToday;

    [ObservableProperty]
    private string? taskLabel;

    [ObservableProperty]
    private double progress;

    [ObservableProperty]
    private string phaseLabel = "Idle";

    // ── Commands ────────────────────────────────────────────────────────

    [RelayCommand(CanExecute = nameof(CanStart))]
    private void Start()
    {
        if (SelectedPreset is null) return;

        DisposeEngine();

        _activePreset = SelectedPreset;
        _engine = new StudySessionEngine(_activePreset);
        _engine.Tick += OnTick;
        _engine.PhaseChanged += OnPhaseChanged;
        _engine.SessionCompleted += OnSessionCompleted;
        _engine.TaskLabel = TaskLabel;

        TotalRounds = _activePreset.RoundsBeforeLongBreak;
        _engine.Start();
    }

    private bool CanStart() =>
        SelectedPreset is not null &&
        (CurrentState == StudySessionState.Idle || CurrentState == StudySessionState.Completed);

    [RelayCommand(CanExecute = nameof(CanPause))]
    private void Pause() => _engine?.Pause();

    private bool CanPause() =>
        CurrentState == StudySessionState.Focus ||
        CurrentState == StudySessionState.ShortBreak ||
        CurrentState == StudySessionState.LongBreak;

    [RelayCommand(CanExecute = nameof(CanResume))]
    private void Resume() => _engine?.Resume();

    private bool CanResume() => CurrentState == StudySessionState.Paused;

    [RelayCommand]
    private void Skip() => _engine?.Skip();

    [RelayCommand]
    private void Reset()
    {
        _engine?.Reset();
        RemainingDisplay = "00:00";
        Progress = 0;
        PhaseLabel = "Idle";
        CurrentRound = 0;
    }

    [RelayCommand]
    private void SavePreset()
    {
        if (SelectedPreset is null) return;

        // Clone the selected preset for saving (if it's a new one, Id will be 0)
        var preset = new StudyPreset
        {
            Name = SelectedPreset.Name,
            FocusMinutes = SelectedPreset.FocusMinutes,
            ShortBreakMinutes = SelectedPreset.ShortBreakMinutes,
            LongBreakMinutes = SelectedPreset.LongBreakMinutes,
            RoundsBeforeLongBreak = SelectedPreset.RoundsBeforeLongBreak,
            AutoStartFocus = SelectedPreset.AutoStartFocus,
            AutoStartBreaks = SelectedPreset.AutoStartBreaks,
            SoundEnabled = SelectedPreset.SoundEnabled,
            WebhookEnabled = SelectedPreset.WebhookEnabled,
        };

        if (SelectedPreset.Id > 0)
        {
            preset.Id = SelectedPreset.Id;
            _presetRepo.UpdateStudyPreset(preset);
        }
        else
        {
            _presetRepo.AddStudyPreset(preset);
        }

        LoadPresets();
    }

    // ── Engine event handlers ───────────────────────────────────────────

    private void OnTick(TimeSpan remaining)
    {
        App.Current.Dispatcher.BeginInvoke(() =>
        {
            RemainingDisplay = FormatTimeSpan(remaining);

            var phaseDuration = GetCurrentPhaseDuration();
            Progress = phaseDuration.TotalSeconds > 0
                ? 1.0 - (remaining.TotalSeconds / phaseDuration.TotalSeconds)
                : 0;
        });
    }

    private void OnPhaseChanged(StudySessionState newState)
    {
        App.Current.Dispatcher.BeginInvoke(() =>
        {
            CurrentState = newState;
            CurrentRound = _engine?.CurrentRound ?? 0;
            FocusMinutesToday = _engine?.FocusMinutesToday ?? 0;
            CompletedBlocksToday = _engine?.CompletedBlocksToday ?? 0;

            PhaseLabel = newState switch
            {
                StudySessionState.Focus => "Focus",
                StudySessionState.ShortBreak => "Short Break",
                StudySessionState.LongBreak => "Long Break",
                StudySessionState.Paused => "Paused",
                StudySessionState.Completed => "Completed",
                _ => "Idle"
            };

            NotifyCommandStates();

            // Notification on phase change
            if (newState == StudySessionState.Focus)
                _notification.ShowNotification("Focus Time", "Time to concentrate!");
            else if (newState == StudySessionState.ShortBreak)
                _notification.ShowNotification("Short Break", "Take a quick breather.");
            else if (newState == StudySessionState.LongBreak)
                _notification.ShowNotification("Long Break", "Great work! Take a longer rest.");

            if (_activePreset?.WebhookEnabled == true)
            {
                var eventName = newState switch
                {
                    StudySessionState.Focus => "study.focus_started",
                    StudySessionState.ShortBreak or StudySessionState.LongBreak => "study.break_started",
                    StudySessionState.Completed => "study.completed",
                    _ => null
                };

                if (eventName is not null)
                    FireWebhookAsync(eventName);
            }
        });
    }

    private void OnSessionCompleted()
    {
        App.Current.Dispatcher.BeginInvoke(() =>
        {
            Progress = 1.0;
            RemainingDisplay = "00:00";

            _notification.ShowNotification("Study Session Complete",
                $"All rounds finished! {FocusMinutesToday} focus minutes today.");

            if (_activePreset is not null)
            {
                _history.RecordFocusCompleted(
                    TaskLabel,
                    _activePreset.FocusMinutes * _activePreset.RoundsBeforeLongBreak * 60);
            }

            if (_activePreset?.WebhookEnabled == true)
                FireWebhookAsync("study.completed");
        });
    }

    // ── Helpers ─────────────────────────────────────────────────────────

    private void LoadPresets()
    {
        Presets.Clear();
        foreach (var p in _presetRepo.GetAllStudyPresets())
            Presets.Add(p);

        SelectedPreset ??= Presets.FirstOrDefault();
    }

    private TimeSpan GetCurrentPhaseDuration()
    {
        if (_activePreset is null) return TimeSpan.Zero;

        return CurrentState switch
        {
            StudySessionState.Focus => TimeSpan.FromMinutes(_activePreset.FocusMinutes),
            StudySessionState.ShortBreak => TimeSpan.FromMinutes(_activePreset.ShortBreakMinutes),
            StudySessionState.LongBreak => TimeSpan.FromMinutes(_activePreset.LongBreakMinutes),
            _ => TimeSpan.Zero
        };
    }

    private void NotifyCommandStates()
    {
        StartCommand.NotifyCanExecuteChanged();
        PauseCommand.NotifyCanExecuteChanged();
        ResumeCommand.NotifyCanExecuteChanged();
    }

    private async void FireWebhookAsync(string eventName)
    {
        var settings = _settingsRepo.GetSettings();
        if (!settings.WebhooksEnabled) return;

        var webhook = _webhookFactory();
        if (webhook is null) return;

        await webhook.SendAsync(new WebhookEvent
        {
            Event = eventName,
            TimestampUtc = DateTime.UtcNow,
            TimerName = _activePreset?.Name,
            Message = $"Round {CurrentRound}/{TotalRounds} - {PhaseLabel}",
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
            _engine.PhaseChanged -= OnPhaseChanged;
            _engine.SessionCompleted -= OnSessionCompleted;
            _engine.Dispose();
            _engine = null;
        }
    }

    public void Dispose()
    {
        DisposeEngine();
    }
}
