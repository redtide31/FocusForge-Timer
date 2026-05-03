#nullable enable

using FocusForge.App.Models;

namespace FocusForge.App.Services;

/// <summary>
/// Manages Tabata/Interval and Tempo workout sessions using <see cref="TimerEngine"/>.
/// Testable, no WPF dependencies. All events fire outside locks.
/// </summary>
public sealed class WorkoutEngine : IDisposable
{
    private readonly WorkoutPreset _preset;
    private readonly TimerEngine _timer;
    private readonly object _lock = new();

    // Phase queue built at Start() time
    private List<PhaseStep> _steps = new();
    private int _stepIndex;

    private WorkoutPhase _currentPhase;
    private bool _isPaused;
    private int _currentRound;
    private int _currentSet;
    private int _currentRep;
    private TimeSpan _currentStepDuration;

    public WorkoutEngine(WorkoutPreset preset)
    {
        _preset = preset ?? throw new ArgumentNullException(nameof(preset));
        _timer = new TimerEngine();
        _timer.Tick += remaining => Tick?.Invoke(remaining);
        _timer.Completed += OnStepCompleted;

        _currentPhase = WorkoutPhase.Idle;
    }

    // ── Properties ──────────────────────────────────────────────────────

    public WorkoutPhase CurrentPhase
    {
        get { lock (_lock) return _currentPhase; }
    }

    public bool IsPaused
    {
        get { lock (_lock) return _isPaused; }
    }

    public int CurrentRound
    {
        get { lock (_lock) return _currentRound; }
    }

    public int TotalRounds => _preset.WorkoutType == WorkoutType.Tabata ? _preset.Rounds : 0;

    public int CurrentSet
    {
        get { lock (_lock) return _currentSet; }
    }

    public int TotalSets => _preset.WorkoutType == WorkoutType.Tabata
        ? _preset.Sets
        : _preset.TempoSets;

    public int CurrentRep
    {
        get { lock (_lock) return _currentRep; }
    }

    public int TotalReps => _preset.Reps;

    public TimeSpan Remaining => _timer.Remaining;

    public TimeSpan CurrentStepDuration
    {
        get { lock (_lock) return _currentStepDuration; }
    }

    /// <summary>Total number of timed steps in the workout.</summary>
    public int TotalSteps
    {
        get { lock (_lock) return _steps.Count > 0 ? _steps.Count - 1 : 0; } // exclude terminal Complete step
    }

    /// <summary>Current step index (0-based), useful for progress calculation.</summary>
    public int CurrentStepIndex
    {
        get { lock (_lock) return _stepIndex; }
    }

    // ── Events ──────────────────────────────────────────────────────────

    public event Action<WorkoutPhase>? PhaseChanged;
    public event Action? WorkoutCompleted;
    public event Action<TimeSpan>? Tick;

    // ── Public methods ──────────────────────────────────────────────────

    public void Start()
    {
        lock (_lock)
        {
            _steps = BuildSteps();
            _stepIndex = 0;
            _currentRound = 0;
            _currentSet = 0;
            _currentRep = 0;
            _isPaused = false;
            _currentStepDuration = TimeSpan.Zero;
        }

        RunCurrentStep();
    }

    public void Pause()
    {
        lock (_lock)
        {
            if (_currentPhase == WorkoutPhase.Idle || _currentPhase == WorkoutPhase.Complete)
                return;
            _isPaused = true;
        }
        _timer.Pause();
    }

    public void Resume()
    {
        lock (_lock)
        {
            if (!_isPaused) return;
            _isPaused = false;
        }
        _timer.Resume();
    }

    public void Skip()
    {
        lock (_lock)
        {
            if (_currentPhase == WorkoutPhase.Idle ||
                _currentPhase == WorkoutPhase.Complete)
                return;

            _isPaused = false;
            _timer.Stop();
        }

        Advance();
    }

    public void Reset()
    {
        WorkoutPhase? phaseToFire;
        lock (_lock)
        {
            _timer.Reset();
            _stepIndex = 0;
            _currentRound = 0;
            _currentSet = 0;
            _currentRep = 0;
            _isPaused = false;
            _currentStepDuration = TimeSpan.Zero;
            phaseToFire = SetPhaseLocked(WorkoutPhase.Idle);
        }
        FirePhaseChanged(phaseToFire);
    }

    // ── Step builder ────────────────────────────────────────────────────

    private record PhaseStep(WorkoutPhase Phase, int DurationSeconds, int Set, int Round, int Rep);

    private List<PhaseStep> BuildSteps()
    {
        var steps = new List<PhaseStep>();

        if (_preset.WorkoutType == WorkoutType.Tabata)
            BuildTabataSteps(steps);
        else
            BuildTempoSteps(steps);

        return steps;
    }

    private void BuildTabataSteps(List<PhaseStep> steps)
    {
        if (_preset.WarmupSeconds > 0)
            steps.Add(new(WorkoutPhase.Warmup, _preset.WarmupSeconds, 0, 0, 0));

        for (int set = 1; set <= _preset.Sets; set++)
        {
            for (int round = 1; round <= _preset.Rounds; round++)
            {
                if (_preset.WorkSeconds > 0)
                    steps.Add(new(WorkoutPhase.Work, _preset.WorkSeconds, set, round, 0));

                if (_preset.RestSeconds > 0)
                    steps.Add(new(WorkoutPhase.Rest, _preset.RestSeconds, set, round, 0));
            }

            if (set < _preset.Sets && _preset.SetRestSeconds > 0)
                steps.Add(new(WorkoutPhase.SetRest, _preset.SetRestSeconds, set, 0, 0));
        }

        if (_preset.CooldownSeconds > 0)
            steps.Add(new(WorkoutPhase.Cooldown, _preset.CooldownSeconds, 0, 0, 0));

        // Terminal marker (not a timed step)
        steps.Add(new(WorkoutPhase.Complete, 0, 0, 0, 0));
    }

    private void BuildTempoSteps(List<PhaseStep> steps)
    {
        for (int set = 1; set <= _preset.TempoSets; set++)
        {
            for (int rep = 1; rep <= _preset.Reps; rep++)
            {
                if (_preset.EccentricSeconds > 0)
                    steps.Add(new(WorkoutPhase.EccentricPhase, _preset.EccentricSeconds, set, 0, rep));

                if (_preset.PauseBottomSeconds > 0)
                    steps.Add(new(WorkoutPhase.PauseBottom, _preset.PauseBottomSeconds, set, 0, rep));

                if (_preset.ConcentricSeconds > 0)
                    steps.Add(new(WorkoutPhase.ConcentricPhase, _preset.ConcentricSeconds, set, 0, rep));

                if (_preset.PauseTopSeconds > 0)
                    steps.Add(new(WorkoutPhase.PauseTop, _preset.PauseTopSeconds, set, 0, rep));
            }

            if (set < _preset.TempoSets && _preset.TempoRestSeconds > 0)
                steps.Add(new(WorkoutPhase.SetRest, _preset.TempoRestSeconds, set, 0, 0));
        }

        // Terminal marker
        steps.Add(new(WorkoutPhase.Complete, 0, 0, 0, 0));
    }

    // ── Step execution ──────────────────────────────────────────────────

    private void OnStepCompleted()
    {
        Advance();
    }

    private void Advance()
    {
        lock (_lock)
        {
            _stepIndex++;
        }
        RunCurrentStep();
    }

    private void RunCurrentStep()
    {
        PhaseStep step;
        WorkoutPhase? phaseToFire;
        bool fireCompleted = false;

        lock (_lock)
        {
            if (_stepIndex >= _steps.Count)
            {
                // Safety: shouldn't happen normally since we have a terminal Complete step
                phaseToFire = SetPhaseLocked(WorkoutPhase.Complete);
                fireCompleted = true;
                _currentStepDuration = TimeSpan.Zero;
                step = new(WorkoutPhase.Complete, 0, 0, 0, 0);
            }
            else
            {
                step = _steps[_stepIndex];
                _currentStepDuration = TimeSpan.FromSeconds(step.DurationSeconds);

                // Update tracking counters
                if (step.Set > 0) _currentSet = step.Set;
                if (step.Round > 0) _currentRound = step.Round;
                if (step.Rep > 0) _currentRep = step.Rep;

                phaseToFire = SetPhaseLocked(step.Phase);

                if (step.Phase == WorkoutPhase.Complete)
                    fireCompleted = true;
            }
        }

        // Fire events outside lock
        FirePhaseChanged(phaseToFire);
        if (fireCompleted)
        {
            WorkoutCompleted?.Invoke();
            return;
        }

        if (step.DurationSeconds > 0)
        {
            _timer.Start(TimeSpan.FromSeconds(step.DurationSeconds));
        }
        else
        {
            // Zero-duration step — skip immediately
            Advance();
        }
    }

    private WorkoutPhase? SetPhaseLocked(WorkoutPhase phase)
    {
        if (_currentPhase == phase) return null;
        _currentPhase = phase;
        return phase;
    }

    private void FirePhaseChanged(WorkoutPhase? phase)
    {
        if (phase.HasValue)
            PhaseChanged?.Invoke(phase.Value);
    }

    // ── IDisposable ─────────────────────────────────────────────────────

    public void Dispose()
    {
        _timer.Dispose();
    }
}
