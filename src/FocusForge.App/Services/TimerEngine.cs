#nullable enable

using System.Diagnostics;
using FocusForge.App.Models;
using SystemTimer = System.Timers.Timer;

namespace FocusForge.App.Services;

/// <summary>
/// General-purpose countdown timer engine. Uses DateTime.UtcNow for accuracy
/// (survives sleep/resume). Thread-safe, no WPF dependencies.
/// </summary>
public sealed class TimerEngine : IDisposable
{
    private readonly object _lock = new();
    private readonly SystemTimer _timer;

    private TimeSpan _totalDuration;
    private TimeSpan _remaining;
    private DateTime _lastCheckUtc;
    private TimerState _state;
    private bool _disposed;

    public TimerEngine()
    {
        _timer = new SystemTimer(100) { AutoReset = true };
        _timer.Elapsed += OnTimerElapsed;
        _state = TimerState.Idle;
    }

    // ── Properties ──────────────────────────────────────────────────────

    public TimeSpan Remaining
    {
        get { lock (_lock) return _remaining; }
    }

    public TimeSpan TotalDuration
    {
        get { lock (_lock) return _totalDuration; }
    }

    public TimerState State
    {
        get { lock (_lock) return _state; }
    }

    public bool IsRunning
    {
        get { lock (_lock) return _state == TimerState.Running; }
    }

    // ── Events ──────────────────────────────────────────────────────────

    /// <summary>Fires approximately every 100 ms while running, with the remaining time.</summary>
    public event Action<TimeSpan>? Tick;

    /// <summary>Fires when the countdown reaches zero.</summary>
    public event Action? Completed;

    /// <summary>Fires whenever <see cref="State"/> changes.</summary>
    public event Action<TimerState>? StateChanged;

    // ── Public methods ──────────────────────────────────────────────────

    /// <summary>Start a new countdown for the given duration.</summary>
    public void Start(TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(duration), "Duration must be positive.");

        TimerState? stateToFire;
        lock (_lock)
        {
            _totalDuration = duration;
            _remaining = duration;
            _lastCheckUtc = DateTime.UtcNow;
            stateToFire = SetStateLocked(TimerState.Running);
            _timer.Start();
        }
        FireStateChanged(stateToFire);
    }

    public void Pause()
    {
        TimerState? stateToFire;
        lock (_lock)
        {
            if (_state != TimerState.Running) return;
            UpdateRemaining();
            _timer.Stop();
            stateToFire = SetStateLocked(TimerState.Paused);
        }
        FireStateChanged(stateToFire);
    }

    public void Resume()
    {
        TimerState? stateToFire;
        lock (_lock)
        {
            if (_state != TimerState.Paused) return;
            _lastCheckUtc = DateTime.UtcNow;
            stateToFire = SetStateLocked(TimerState.Running);
            _timer.Start();
        }
        FireStateChanged(stateToFire);
    }

    /// <summary>Stops the timer and resets remaining to zero.</summary>
    public void Stop()
    {
        TimerState? stateToFire;
        lock (_lock)
        {
            _timer.Stop();
            _remaining = TimeSpan.Zero;
            stateToFire = SetStateLocked(TimerState.Idle);
        }
        FireStateChanged(stateToFire);
    }

    /// <summary>Stops the timer and resets remaining to the original duration.</summary>
    public void Reset()
    {
        TimerState? stateToFire;
        lock (_lock)
        {
            _timer.Stop();
            _remaining = _totalDuration;
            stateToFire = SetStateLocked(TimerState.Idle);
        }
        FireStateChanged(stateToFire);
    }

    // ── Internals ───────────────────────────────────────────────────────

    private void OnTimerElapsed(object? sender, System.Timers.ElapsedEventArgs e)
    {
        TimeSpan snapshot;
        bool completed;
        TimerState? stateToFire = null;

        lock (_lock)
        {
            if (_state != TimerState.Running) return;

            UpdateRemaining();
            snapshot = _remaining;
            completed = _remaining <= TimeSpan.Zero;

            if (completed)
            {
                _remaining = TimeSpan.Zero;
                _timer.Stop();
                stateToFire = SetStateLocked(TimerState.Completed);
            }
        }

        // Raise all events outside the lock to prevent deadlocks.
        Tick?.Invoke(completed ? TimeSpan.Zero : snapshot);
        FireStateChanged(stateToFire);

        if (completed)
        {
            Completed?.Invoke();
        }
    }

    /// <summary>
    /// Updates <see cref="_remaining"/> based on real wall-clock time.
    /// Must be called under <see cref="_lock"/>.
    /// </summary>
    private void UpdateRemaining()
    {
        var now = DateTime.UtcNow;
        var elapsed = now - _lastCheckUtc;
        _lastCheckUtc = now;

        _remaining -= elapsed;
        if (_remaining < TimeSpan.Zero)
            _remaining = TimeSpan.Zero;
    }

    /// <summary>
    /// Sets state under lock. Returns the new state if changed (to fire event outside lock),
    /// or null if no change.
    /// </summary>
    private TimerState? SetStateLocked(TimerState newState)
    {
        if (_state == newState) return null;
        _state = newState;
        return newState;
    }

    private void FireStateChanged(TimerState? state)
    {
        if (state.HasValue)
            StateChanged?.Invoke(state.Value);
    }

    // ── IDisposable ─────────────────────────────────────────────────────

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _timer.Elapsed -= OnTimerElapsed;
        _timer.Stop();
        _timer.Dispose();
    }
}
