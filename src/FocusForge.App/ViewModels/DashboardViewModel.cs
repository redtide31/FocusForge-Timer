#nullable enable

using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FocusForge.App.Data;
using FocusForge.App.Models;
using FocusForge.App.Services;

namespace FocusForge.App.ViewModels;

/// <summary>
/// Dashboard / home screen ViewModel. Shows a clock, today's schedule,
/// a daily summary, and quick-action buttons that request navigation.
/// </summary>
public partial class DashboardViewModel : ObservableObject, IDisposable
{
    private readonly TimeBlockRepository _timeBlockRepo;
    private readonly HistoryService _historyService;
    private readonly SettingsRepository _settingsRepo;
    private readonly DispatcherTimer _clockTimer;

    public DashboardViewModel(
        TimeBlockRepository timeBlockRepo,
        HistoryService historyService,
        SettingsRepository settingsRepo)
    {
        _timeBlockRepo = timeBlockRepo ?? throw new ArgumentNullException(nameof(timeBlockRepo));
        _historyService = historyService ?? throw new ArgumentNullException(nameof(historyService));
        _settingsRepo = settingsRepo ?? throw new ArgumentNullException(nameof(settingsRepo));

        _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += (_, _) => UpdateCurrentTime();
        _clockTimer.Start();

        UpdateCurrentTime();
        Refresh();
    }

    // ── Events ──────────────────────────────────────────────────────────

    /// <summary>
    /// Raised when a quick action wants the shell to navigate to another page.
    /// The string argument is the target page name (e.g. "Timer", "Study").
    /// </summary>
    public event Action<string>? NavigationRequested;

    // ── Properties ──────────────────────────────────────────────────────

    [ObservableProperty]
    private string currentTime = string.Empty;

    [ObservableProperty]
    private string? activeTimerInfo;

    [ObservableProperty]
    private DailySummary? todaySummary;

    [ObservableProperty]
    private string? nextNotification;

    public ObservableCollection<TimeBlock> TodaySchedule { get; } = new();

    // ── Commands ────────────────────────────────────────────────────────

    [RelayCommand]
    private void StartStudy() => NavigationRequested?.Invoke("Study");

    [RelayCommand]
    private void StartTimer() => NavigationRequested?.Invoke("Timer");

    [RelayCommand]
    private void StartTabata() => NavigationRequested?.Invoke("Workout");

    [RelayCommand]
    private void StartTempo() => NavigationRequested?.Invoke("Workout");

    [RelayCommand]
    private void OpenPlanner() => NavigationRequested?.Invoke("Planner");

    [RelayCommand]
    private void Refresh()
    {
        // Today's time blocks
        var today = DateOnly.FromDateTime(DateTime.Now);
        var blocks = _timeBlockRepo.GetBlocksForDate(today);

        TodaySchedule.Clear();
        foreach (var block in blocks)
            TodaySchedule.Add(block);

        // Daily summary
        TodaySummary = _historyService.GetTodaySummary();

        // Next notification: find the nearest upcoming block with notification
        var now = DateTime.Now.TimeOfDay;
        TimeBlock? next = null;
        foreach (var block in blocks)
        {
            if (block.StartTime > now && (block.NotifyAtStart || block.NotifyMinutesBefore.HasValue))
            {
                next = block;
                break; // blocks are sorted by StartTime
            }
        }

        NextNotification = next is not null
            ? $"{next.Title} at {FormatTimeSpan(next.StartTime)}"
            : null;
    }

    // ── Helpers ─────────────────────────────────────────────────────────

    private void UpdateCurrentTime()
    {
        var settings = _settingsRepo.GetSettings();
        var now = DateTime.Now;

        string format;
        if (settings.Use24HourFormat)
            format = settings.ShowSeconds ? "HH:mm:ss" : "HH:mm";
        else
            format = settings.ShowSeconds ? "h:mm:ss tt" : "h:mm tt";

        CurrentTime = now.ToString(format);
    }

    private static string FormatTimeSpan(TimeSpan ts)
    {
        return ts.Hours > 0
            ? $"{ts.Hours}:{ts.Minutes:D2}:{ts.Seconds:D2}"
            : $"{ts.Minutes}:{ts.Seconds:D2}";
    }

    public void Dispose()
    {
        _clockTimer.Stop();
    }
}
