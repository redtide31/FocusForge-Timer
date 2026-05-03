#nullable enable

using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using FocusForge.App.Data;
using FocusForge.App.Models;
using FocusForge.App.Security;
using FocusForge.App.Services;
using FocusForge.App.ViewModels;
using FocusForge.App.Views;
using FocusForge.App.Webhooks;
using AppThemeMode = FocusForge.App.Models.ThemeMode;

namespace FocusForge.App;

/// <summary>
/// Application entry point. Performs poor-man's DI by constructing all
/// services, repositories, and ViewModels manually in <see cref="OnStartup"/>.
/// </summary>
public partial class App : System.Windows.Application
{
    // Keep a reference to the shared DbContext for the lifetime of the app.
    private FocusForgeDbContext? _dbContext;
    private PlannerReminderService? _plannerReminderService;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // ── Global exception handlers ──────────────────────────────────
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;

        // ── Database ───────────────────────────────────────────────────
        FocusForgeDbContext.EnsureCreated();
        _dbContext = new FocusForgeDbContext();

        // ── Repositories ───────────────────────────────────────────────
        var settingsRepo   = new SettingsRepository(_dbContext);
        var historyRepo    = new HistoryRepository(_dbContext);
        var presetRepo     = new PresetRepository(_dbContext);
        var timeBlockRepo  = new TimeBlockRepository(_dbContext);

        // Seed default presets if tables are empty
        presetRepo.SeedDefaultsIfEmpty();

        // ── Services ───────────────────────────────────────────────────
        var notificationService = new NotificationService();
        var historyService      = new HistoryService(historyRepo);
        var secureStorage       = new SecureStorageService();

        // Webhook factory: creates a WebhookService on demand using current settings
        Func<WebhookService?> webhookFactory = () =>
        {
            var settings = settingsRepo.GetSettings();
            if (!settings.WebhooksEnabled || string.IsNullOrWhiteSpace(settings.DefaultWebhookUrl))
                return null;

            string? secret = null;
            if (settings.WebhookSecretEncrypted is { Length: > 0 })
            {
                try { secret = secureStorage.DecryptString(settings.WebhookSecretEncrypted); }
                catch { /* If decryption fails, proceed without a secret */ }
            }

            return new WebhookService(
                settings.DefaultWebhookUrl,
                secret,
                settings.AllowPrivateIpWebhooks);
        };

        // ── ViewModel factories ────────────────────────────────────────
        MainViewModel? mainViewModel = null;

        Func<DashboardViewModel> dashboardFactory = () =>
        {
            var dashboard = new DashboardViewModel(timeBlockRepo, historyService, settingsRepo);
            dashboard.NavigationRequested += page => mainViewModel?.NavigateCommand.Execute(page);
            return dashboard;
        };

        Func<TimerViewModel> timerFactory = () =>
            new TimerViewModel(presetRepo, settingsRepo, notificationService, historyService, webhookFactory);

        Func<StudyViewModel> studyFactory = () =>
            new StudyViewModel(presetRepo, settingsRepo, notificationService, historyService, webhookFactory);

        Func<PlannerViewModel> plannerFactory = () =>
            new PlannerViewModel(timeBlockRepo);

        Func<WorkoutViewModel> workoutFactory = () =>
            new WorkoutViewModel(presetRepo, settingsRepo, notificationService, historyService, webhookFactory);

        Func<SettingsViewModel> settingsFactory = () =>
        {
            var settings = new SettingsViewModel(settingsRepo, secureStorage, webhookFactory);
            settings.SettingsSaved += () =>
            {
                mainViewModel?.RefreshSettings();
                if (mainViewModel is not null)
                    SwitchTheme(mainViewModel.Settings.ThemeMode);
                if (MainWindow is not null && mainViewModel is not null)
                    MainWindow.Topmost = mainViewModel.Settings.AlwaysOnTop;
            };
            return settings;
        };

        _plannerReminderService = new PlannerReminderService(timeBlockRepo, notificationService, webhookFactory);
        _plannerReminderService.Start();

        // ── MainViewModel ──────────────────────────────────────────────
        mainViewModel = new MainViewModel(
            settingsRepo,
            dashboardFactory,
            timerFactory,
            studyFactory,
            plannerFactory,
            workoutFactory,
            settingsFactory);

        // ── Apply theme from saved settings ────────────────────────────
        ApplyTheme(mainViewModel.Settings.ThemeMode);

        // ── Wire up MainWindow ─────────────────────────────────────────
        var window = new MainWindow
        {
            DataContext = mainViewModel,
            Topmost = mainViewModel.Settings.AlwaysOnTop
        };
        MainWindow = window;
        window.Show();
    }

    // ── Theme switching ────────────────────────────────────────────────

    /// <summary>
    /// Applies the specified theme by swapping the first merged ResourceDictionary
    /// (index 0 = theme dictionary, index 1 = SharedStyles).
    /// </summary>
    public void ApplyTheme(AppThemeMode mode)
    {
        var effectiveMode = mode;
        if (mode == AppThemeMode.System)
        {
            effectiveMode = IsSystemDarkMode() ? AppThemeMode.Dark : AppThemeMode.Light;
        }

        var themeUri = effectiveMode switch
        {
            AppThemeMode.Dark => new Uri("Resources/DarkTheme.xaml", UriKind.Relative),
            _              => new Uri("Resources/LightTheme.xaml", UriKind.Relative),
        };

        var mergedDicts = Resources.MergedDictionaries;
        if (mergedDicts.Count > 0)
        {
            mergedDicts[0] = new ResourceDictionary { Source = themeUri };
        }
        else
        {
            mergedDicts.Insert(0, new ResourceDictionary { Source = themeUri });
        }
    }

    /// <summary>
    /// Switches the active theme at runtime. Call from any ViewModel or code-behind.
    /// </summary>
    public static void SwitchTheme(AppThemeMode mode)
    {
        if (Current is App app)
        {
            app.ApplyTheme(mode);
        }
    }

    private static bool IsSystemDarkMode()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var value = key?.GetValue("AppsUseLightTheme");
            return value is int i && i == 0;
        }
        catch
        {
            return false;
        }
    }

    // ── Error handling ─────────────────────────────────────────────────

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Debug.WriteLine($"[FocusForge] Unhandled UI exception: {e.Exception}");
        System.Windows.MessageBox.Show(
            $"An unexpected error occurred:\n\n{e.Exception.Message}",
            "FocusForge - Error",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }

    private static void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        Debug.WriteLine($"[FocusForge] Unhandled domain exception: {e.ExceptionObject}");
        if (e.ExceptionObject is Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"A fatal error occurred:\n\n{ex.Message}",
                "FocusForge - Fatal Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _plannerReminderService?.Dispose();
        _dbContext?.Dispose();
        base.OnExit(e);
    }
}
