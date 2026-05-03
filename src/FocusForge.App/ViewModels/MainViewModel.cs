#nullable enable

using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FocusForge.App.Data;
using FocusForge.App.Models;
using FocusForge.App.Services;
using FocusForge.App.Views;

namespace FocusForge.App.ViewModels;

/// <summary>
/// Top-level shell ViewModel. Owns page navigation, the clock display,
/// and the shared <see cref="AppSettings"/> instance.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly SettingsRepository _settingsRepo;
    private readonly DispatcherTimer _clockTimer;

    // ── Child ViewModel factories / instances ───────────────────────────
    private readonly Func<DashboardViewModel> _dashboardFactory;
    private readonly Func<TimerViewModel> _timerFactory;
    private readonly Func<StudyViewModel> _studyFactory;
    private readonly Func<PlannerViewModel> _plannerFactory;
    private readonly Func<WorkoutViewModel> _workoutFactory;
    private readonly Func<SettingsViewModel> _settingsFactory;

    public MainViewModel(
        SettingsRepository settingsRepo,
        Func<DashboardViewModel> dashboardFactory,
        Func<TimerViewModel> timerFactory,
        Func<StudyViewModel> studyFactory,
        Func<PlannerViewModel> plannerFactory,
        Func<WorkoutViewModel> workoutFactory,
        Func<SettingsViewModel> settingsFactory)
    {
        _settingsRepo = settingsRepo ?? throw new ArgumentNullException(nameof(settingsRepo));
        _dashboardFactory = dashboardFactory;
        _timerFactory = timerFactory;
        _studyFactory = studyFactory;
        _plannerFactory = plannerFactory;
        _workoutFactory = workoutFactory;
        _settingsFactory = settingsFactory;

        Settings = _settingsRepo.GetSettings();
        UpdateCurrentTime();

        _clockTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _clockTimer.Tick += (_, _) => UpdateCurrentTime();
        _clockTimer.Start();

        // Start on Dashboard
        CurrentView = _dashboardFactory();
        CurrentPageName = "Dashboard";
    }

    // ── Properties ──────────────────────────────────────────────────────

    [ObservableProperty]
    private ObservableObject? currentView;

    [ObservableProperty]
    private string currentPageName = "Dashboard";

    [ObservableProperty]
    private string currentTime = string.Empty;

    public AppSettings Settings { get; private set; }

    // ── Commands ────────────────────────────────────────────────────────

    [RelayCommand]
    private void Navigate(string pageName)
    {
        CurrentView = pageName switch
        {
            "Dashboard" => _dashboardFactory(),
            "Timer" => _timerFactory(),
            "Study" => _studyFactory(),
            "Planner" => _plannerFactory(),
            "Workout" => _workoutFactory(),
            "Settings" => _settingsFactory(),
            _ => CurrentView
        };

        CurrentPageName = pageName;
    }

    [RelayCommand]
    private void OpenSnake()
    {
        var window = new SnakeWindow
        {
            Owner = App.Current.MainWindow
        };
        window.Show();
        window.Activate();
    }

    /// <summary>
    /// Reloads <see cref="Settings"/> from the database
    /// (e.g., after the Settings page saves changes).
    /// </summary>
    public void RefreshSettings()
    {
        Settings = _settingsRepo.GetSettings();
        OnPropertyChanged(nameof(Settings));
        UpdateCurrentTime();
    }

    // ── Helpers ─────────────────────────────────────────────────────────

    private void UpdateCurrentTime()
    {
        var now = DateTime.Now;

        string format;
        if (Settings.Use24HourFormat)
            format = Settings.ShowSeconds ? "HH:mm:ss" : "HH:mm";
        else
            format = Settings.ShowSeconds ? "h:mm:ss tt" : "h:mm tt";

        CurrentTime = now.ToString(format);
    }
}
