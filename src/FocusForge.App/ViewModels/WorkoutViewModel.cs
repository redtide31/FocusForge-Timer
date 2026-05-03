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
/// ViewModel for the workout page (Tabata and Tempo tabs).
/// Wraps <see cref="WorkoutEngine"/> and exposes preset management,
/// phase/round/set/rep tracking, and completion side-effects.
/// </summary>
public partial class WorkoutViewModel : ObservableObject, IDisposable
{
    private readonly PresetRepository _presetRepo;
    private readonly SettingsRepository _settingsRepo;
    private readonly NotificationService _notification;
    private readonly HistoryService _history;
    private readonly Func<WebhookService?> _webhookFactory;

    private WorkoutEngine? _engine;
    private WorkoutPreset? _activePreset;
    private DateTime _sessionStartUtc;

    public WorkoutViewModel(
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

    [ObservableProperty]
    private WorkoutType selectedWorkoutType = WorkoutType.Tabata;

    public ObservableCollection<WorkoutPreset> TabataPresets { get; } = new();
    public ObservableCollection<WorkoutPreset> TempoPresets { get; } = new();

    [ObservableProperty]
    private WorkoutPreset? selectedPreset;

    // ── Tabata editing fields ───────────────────────────────────────────

    [ObservableProperty]
    private int warmup;

    [ObservableProperty]
    private int work = 20;

    [ObservableProperty]
    private int rest = 10;

    [ObservableProperty]
    private int rounds = 8;

    [ObservableProperty]
    private int sets = 1;

    [ObservableProperty]
    private int setRest = 60;

    [ObservableProperty]
    private int cooldown;

    // ── Tempo editing fields ────────────────────────────────────────────

    [ObservableProperty]
    private string? exerciseName;

    [ObservableProperty]
    private int eccentricSec = 3;

    [ObservableProperty]
    private int pauseBottomSec = 1;

    [ObservableProperty]
    private int concentricSec = 2;

    [ObservableProperty]
    private int pauseTopSec = 1;

    [ObservableProperty]
    private int reps = 10;

    [ObservableProperty]
    private int tempoSets = 3;

    [ObservableProperty]
    private int tempoRest = 60;

    // ── Session tracking ────────────────────────────────────────────────

    [ObservableProperty]
    private WorkoutPhase currentPhase = WorkoutPhase.Idle;

    [ObservableProperty]
    private string phaseLabel = "Idle";

    [ObservableProperty]
    private int currentRound;

    [ObservableProperty]
    private int totalRounds;

    [ObservableProperty]
    private int currentSet;

    [ObservableProperty]
    private int totalSets;

    [ObservableProperty]
    private int currentRep;

    [ObservableProperty]
    private int totalReps;

    [ObservableProperty]
    private string remainingDisplay = "00:00";

    [ObservableProperty]
    private double progress;

    // ── Property-change hooks ───────────────────────────────────────────

    partial void OnSelectedPresetChanged(WorkoutPreset? value)
    {
        if (value is null) return;
        LoadFromPreset(value);
    }

    partial void OnSelectedWorkoutTypeChanged(WorkoutType value)
    {
        SelectedPreset = null;
    }

    // ── Commands ────────────────────────────────────────────────────────

    [RelayCommand(CanExecute = nameof(CanStart))]
    private void Start()
    {
        DisposeEngine();

        _activePreset = BuildPresetFromFields();
        _engine = new WorkoutEngine(_activePreset);
        _engine.Tick += OnTick;
        _engine.PhaseChanged += OnPhaseChanged;
        _engine.WorkoutCompleted += OnWorkoutCompleted;

        TotalRounds = _engine.TotalRounds;
        TotalSets = _engine.TotalSets;
        TotalReps = _engine.TotalReps;

        _sessionStartUtc = DateTime.UtcNow;
        _engine.Start();
    }

    private bool CanStart() =>
        CurrentPhase == WorkoutPhase.Idle || CurrentPhase == WorkoutPhase.Complete;

    [RelayCommand(CanExecute = nameof(CanPause))]
    private void Pause() => _engine?.Pause();

    private bool CanPause() =>
        CurrentPhase != WorkoutPhase.Idle && CurrentPhase != WorkoutPhase.Complete;

    [RelayCommand(CanExecute = nameof(CanResume))]
    private void Resume() => _engine?.Resume();

    // Engine does not expose a "paused" property, so we track via TimerEngine state
    private bool CanResume() =>
        CurrentPhase != WorkoutPhase.Idle && CurrentPhase != WorkoutPhase.Complete;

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
        CurrentSet = 0;
        CurrentRep = 0;
    }

    [RelayCommand]
    private void SavePreset()
    {
        var preset = BuildPresetFromFields();
        preset.Name = string.IsNullOrWhiteSpace(preset.Name) ? "Untitled" : preset.Name;

        if (SelectedPreset is not null && SelectedPreset.Id > 0)
        {
            preset.Id = SelectedPreset.Id;
            _presetRepo.UpdateWorkoutPreset(preset);
        }
        else
        {
            _presetRepo.AddWorkoutPreset(preset);
        }

        LoadPresets();
    }

    // ── Engine event handlers ───────────────────────────────────────────

    private void OnTick(TimeSpan remaining)
    {
        App.Current.Dispatcher.BeginInvoke(() =>
        {
            RemainingDisplay = FormatTimeSpan(remaining);

            // Progress based on completed steps + fraction of current step
            var engine = _engine;
            if (engine is not null)
            {
                var totalSteps = engine.TotalSteps;
                var currentStep = engine.CurrentStepIndex;
                if (totalSteps > 0)
                {
                    var stepDuration = engine.CurrentStepDuration;
                    var stepFraction = stepDuration.TotalSeconds > 0
                        ? 1.0 - (remaining.TotalSeconds / stepDuration.TotalSeconds)
                        : 1.0;

                    stepFraction = Math.Clamp(stepFraction, 0, 1);
                    Progress = Math.Clamp((currentStep + stepFraction) / totalSteps, 0, 1);
                }
                else
                {
                    Progress = 0;
                }
            }
        });
    }

    private void OnPhaseChanged(WorkoutPhase phase)
    {
        App.Current.Dispatcher.BeginInvoke(() =>
        {
            CurrentPhase = phase;
            CurrentRound = _engine?.CurrentRound ?? 0;
            CurrentSet = _engine?.CurrentSet ?? 0;
            CurrentRep = _engine?.CurrentRep ?? 0;

            PhaseLabel = phase switch
            {
                WorkoutPhase.Warmup => "Warmup",
                WorkoutPhase.Work => "WORK!",
                WorkoutPhase.Rest => "Rest",
                WorkoutPhase.SetRest => "Set Rest",
                WorkoutPhase.Cooldown => "Cooldown",
                WorkoutPhase.EccentricPhase => "Eccentric (Down)",
                WorkoutPhase.PauseBottom => "Pause (Bottom)",
                WorkoutPhase.ConcentricPhase => "Concentric (Up)",
                WorkoutPhase.PauseTop => "Pause (Top)",
                WorkoutPhase.Complete => "Complete!",
                _ => "Idle"
            };

            NotifyCommandStates();

            // Notification on key phases
            if (phase == WorkoutPhase.Work)
                _notification.PlaySound("exclamation");
            else if (phase == WorkoutPhase.Rest || phase == WorkoutPhase.SetRest)
                _notification.PlaySound("asterisk");

            FireWebhookAsync("workout.phase_changed", 0);
        });
    }

    private void OnWorkoutCompleted()
    {
        App.Current.Dispatcher.BeginInvoke(() =>
        {
            Progress = 1.0;
            RemainingDisplay = "00:00";

            var durationSeconds = (int)(DateTime.UtcNow - _sessionStartUtc).TotalSeconds;
            var presetName = _activePreset?.Name ?? "Workout";

            _notification.ShowNotification("Workout Complete", $"{presetName} finished!");

            _history.RecordWorkoutCompleted(presetName, durationSeconds);

            FireWebhookAsync("workout.completed", durationSeconds);
        });
    }

    // ── Helpers ─────────────────────────────────────────────────────────

    private void LoadPresets()
    {
        TabataPresets.Clear();
        TempoPresets.Clear();

        foreach (var p in _presetRepo.GetAllWorkoutPresets())
        {
            if (p.WorkoutType == WorkoutType.Tabata)
                TabataPresets.Add(p);
            else
                TempoPresets.Add(p);
        }

        SelectedPreset ??= TabataPresets.FirstOrDefault() ?? TempoPresets.FirstOrDefault();
    }

    private void LoadFromPreset(WorkoutPreset preset)
    {
        SelectedWorkoutType = preset.WorkoutType;

        // Common
        Warmup = preset.WarmupSeconds;
        Cooldown = preset.CooldownSeconds;

        // Tabata
        Work = preset.WorkSeconds;
        Rest = preset.RestSeconds;
        Rounds = preset.Rounds;
        Sets = preset.Sets;
        SetRest = preset.SetRestSeconds;

        // Tempo
        ExerciseName = preset.ExerciseName;
        EccentricSec = preset.EccentricSeconds;
        PauseBottomSec = preset.PauseBottomSeconds;
        ConcentricSec = preset.ConcentricSeconds;
        PauseTopSec = preset.PauseTopSeconds;
        Reps = preset.Reps;
        TempoSets = preset.TempoSets;
        TempoRest = preset.TempoRestSeconds;
    }

    private WorkoutPreset BuildPresetFromFields()
    {
        return new WorkoutPreset
        {
            Name = SelectedWorkoutType == WorkoutType.Tempo
                ? (ExerciseName ?? "Tempo Workout")
                : "Tabata Workout",
            WorkoutType = SelectedWorkoutType,
            WarmupSeconds = Warmup,
            CooldownSeconds = Cooldown,
            WorkSeconds = Work,
            RestSeconds = Rest,
            Rounds = Rounds,
            Sets = Sets,
            SetRestSeconds = SetRest,
            ExerciseName = ExerciseName,
            EccentricSeconds = EccentricSec,
            PauseBottomSeconds = PauseBottomSec,
            ConcentricSeconds = ConcentricSec,
            PauseTopSeconds = PauseTopSec,
            Reps = Reps,
            TempoSets = TempoSets,
            TempoRestSeconds = TempoRest,
        };
    }

    private void NotifyCommandStates()
    {
        StartCommand.NotifyCanExecuteChanged();
        PauseCommand.NotifyCanExecuteChanged();
        ResumeCommand.NotifyCanExecuteChanged();
    }

    private async void FireWebhookAsync(string eventName, int durationSeconds)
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
            _engine.PhaseChanged -= OnPhaseChanged;
            _engine.WorkoutCompleted -= OnWorkoutCompleted;
            _engine.Dispose();
            _engine = null;
        }
    }

    public void Dispose()
    {
        DisposeEngine();
    }
}
