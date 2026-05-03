#nullable enable

using FocusForge.App.Models;

namespace FocusForge.App.Services;

/// <summary>
/// Pomodoro / study-session state machine built on top of <see cref="TimerEngine"/>.
/// Testable, no WPF dependencies. All events fire outside locks to prevent deadlocks.
/// </summary>
public sealed class StudySessionEngine : IDisposable
{
    private readonly StudyPreset _preset;
    private readonly TimerEngine _timer;
    private readonly object _lock = new();

    private StudySessionState _currentState;
    private StudySessionState _stateBeforePause;
    private int _currentRound;
    private int _focusMinutesToday;
    private int _completedBlocksToday;
    private DateOnly _totalsDate = DateOnly.FromDateTime(DateTime.Now);

    public StudySessionEngine(StudyPreset preset)
    {
        _preset = preset ?? throw new ArgumentNullException(nameof(preset));
        _timer = new TimerEngine();
        _timer.Tick += remaining => Tick?.Invoke(remaining);
        _timer.Completed += OnPhaseCompleted;

        _currentState = StudySessionState.Idle;
        _stateBeforePause = StudySessionState.Idle;
        _currentRound = 1;
    }

    // ── Properties ──────────────────────────────────────────────────────

    public StudySessionState CurrentState
    {
        get { lock (_lock) return _currentState; }
    }

    public int CurrentRound
    {
        get { lock (_lock) return _currentRound; }
    }

    public TimeSpan Remaining => _timer.Remaining;

    public int FocusMinutesToday
    {
        get { lock (_lock) return _focusMinutesToday; }
    }

    public int CompletedBlocksToday
    {
        get { lock (_lock) return _completedBlocksToday; }
    }

    public string? TaskLabel { get; set; }

    // ── Events ──────────────────────────────────────────────────────────

    /// <summary>Fires when the session moves to a new phase.</summary>
    public event Action<StudySessionState>? PhaseChanged;

    /// <summary>Fires when the entire session is completed (all rounds done).</summary>
    public event Action? SessionCompleted;

    /// <summary>Fires approximately every 100 ms while running.</summary>
    public event Action<TimeSpan>? Tick;

    // ── Public methods ──────────────────────────────────────────────────

    public void Start()
    {
        StudySessionState? stateToFire;
        lock (_lock)
        {
            ResetDailyTotalsIfNeededLocked();
            _currentRound = 1;
            stateToFire = StartPhaseUnlocked(StudySessionState.Focus);
        }
        FirePhaseChanged(stateToFire);
    }

    public void Pause()
    {
        StudySessionState? stateToFire;
        lock (_lock)
        {
            if (_currentState == StudySessionState.Paused ||
                _currentState == StudySessionState.Idle ||
                _currentState == StudySessionState.Completed)
                return;

            _stateBeforePause = _currentState;
            _timer.Pause();
            stateToFire = SetStateLocked(StudySessionState.Paused);
        }
        FirePhaseChanged(stateToFire);
    }

    public void Resume()
    {
        StudySessionState? stateToFire;
        lock (_lock)
        {
            if (_currentState != StudySessionState.Paused) return;

            stateToFire = SetStateLocked(_stateBeforePause);
            _timer.Resume();
        }
        FirePhaseChanged(stateToFire);
    }

    /// <summary>Skip the current phase and immediately advance to the next one.</summary>
    public void Skip()
    {
        StudySessionState skippedState;
        lock (_lock)
        {
            if (_currentState == StudySessionState.Idle ||
                _currentState == StudySessionState.Completed)
                return;

            skippedState = _currentState == StudySessionState.Paused
                ? _stateBeforePause
                : _currentState;

            _timer.Stop();
        }

        // Simulate completion of the current phase
        AdvanceFrom(skippedState);
    }

    public void Reset()
    {
        StudySessionState? stateToFire;
        lock (_lock)
        {
            _timer.Reset();
            _currentRound = 1;
            stateToFire = SetStateLocked(StudySessionState.Idle);
        }
        FirePhaseChanged(stateToFire);
    }

    // ── Internals ───────────────────────────────────────────────────────

    private void OnPhaseCompleted()
    {
        StudySessionState completed;
        lock (_lock)
        {
            completed = _currentState;
        }
        AdvanceFrom(completed);
    }

    private void AdvanceFrom(StudySessionState completedPhase)
    {
        StudySessionState? stateToFire = null;
        bool fireSessionCompleted = false;

        lock (_lock)
        {
            switch (completedPhase)
            {
                case StudySessionState.Focus:
                    ResetDailyTotalsIfNeededLocked();
                    _completedBlocksToday++;
                    _focusMinutesToday += _preset.FocusMinutes;

                    if (_currentRound < _preset.RoundsBeforeLongBreak)
                    {
                        if (_preset.AutoStartBreaks)
                        {
                            stateToFire = StartPhaseUnlocked(StudySessionState.ShortBreak);
                        }
                        else
                        {
                            stateToFire = SetStateLocked(StudySessionState.Idle);
                        }
                    }
                    else
                    {
                        if (_preset.AutoStartBreaks)
                        {
                            stateToFire = StartPhaseUnlocked(StudySessionState.LongBreak);
                        }
                        else
                        {
                            stateToFire = SetStateLocked(StudySessionState.Idle);
                        }
                    }
                    break;

                case StudySessionState.ShortBreak:
                    _currentRound++;
                    if (_preset.AutoStartFocus)
                    {
                        stateToFire = StartPhaseUnlocked(StudySessionState.Focus);
                    }
                    else
                    {
                        stateToFire = SetStateLocked(StudySessionState.Idle);
                    }
                    break;

                case StudySessionState.LongBreak:
                    _currentRound = 1;
                    if (_preset.AutoStartFocus)
                    {
                        stateToFire = StartPhaseUnlocked(StudySessionState.Focus);
                    }
                    else
                    {
                        stateToFire = SetStateLocked(StudySessionState.Completed);
                        fireSessionCompleted = true;
                    }
                    break;
            }
        }

        // Fire events outside lock
        FirePhaseChanged(stateToFire);
        if (fireSessionCompleted)
            SessionCompleted?.Invoke();
    }

    /// <summary>Must be called under <see cref="_lock"/>. Returns state to fire, or null.</summary>
    private StudySessionState? StartPhaseUnlocked(StudySessionState phase)
    {
        var result = SetStateLocked(phase);

        var duration = phase switch
        {
            StudySessionState.Focus => TimeSpan.FromMinutes(_preset.FocusMinutes),
            StudySessionState.ShortBreak => TimeSpan.FromMinutes(_preset.ShortBreakMinutes),
            StudySessionState.LongBreak => TimeSpan.FromMinutes(_preset.LongBreakMinutes),
            _ => TimeSpan.Zero,
        };

        if (duration > TimeSpan.Zero)
            _timer.Start(duration);

        return result;
    }

    private StudySessionState? SetStateLocked(StudySessionState newState)
    {
        if (_currentState == newState) return null;
        _currentState = newState;
        return newState;
    }

    private void ResetDailyTotalsIfNeededLocked()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        if (today == _totalsDate)
            return;

        _totalsDate = today;
        _completedBlocksToday = 0;
        _focusMinutesToday = 0;
    }

    private void FirePhaseChanged(StudySessionState? state)
    {
        if (state.HasValue)
            PhaseChanged?.Invoke(state.Value);
    }

    // ── IDisposable ─────────────────────────────────────────────────────

    public void Dispose()
    {
        _timer.Dispose();
    }
}
