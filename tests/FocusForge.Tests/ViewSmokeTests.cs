#nullable enable

using System.Threading;
using System.Windows;
using FocusForge.App.Views;

namespace FocusForge.Tests;

public class ViewSmokeTests
{
    [Fact]
    public void AllViews_ConstructOnStaThread()
    {
        Exception? failure = null;

        var thread = new Thread(() =>
        {
            try
            {
                EnsureApplicationResources();

                _ = new DashboardView();
                _ = new TimerView();
                _ = new StudyView();
                _ = new PlannerView();
                _ = new WorkoutView();
                _ = new SettingsView();
                _ = new SnakeWindow();
                _ = new MainWindow();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            finally
            {
                Application.Current?.Shutdown();
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Null(failure);
    }

    private static void EnsureApplicationResources()
    {
        if (Application.Current is null)
            _ = new Application();

        var app = Application.Current ?? throw new InvalidOperationException("WPF application was not initialized.");

        app.Resources.MergedDictionaries.Clear();
        app.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/FocusForge.App;component/Resources/LightTheme.xaml")
        });
        app.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/FocusForge.App;component/Resources/SharedStyles.xaml")
        });
    }
}
