#nullable enable

using System.IO;
using FocusForge.App.Data;
using FocusForge.App.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FocusForge.Tests;

public class SettingsRepositoryTests
{
    [Fact]
    public void SaveSettings_PersistsValues()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"focusforge-tests-{Guid.NewGuid():N}.db");
        try
        {
            var options = new DbContextOptionsBuilder<FocusForgeDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            using (var db = new FocusForgeDbContext(options))
            {
                db.Database.EnsureCreated();
                var repo = new SettingsRepository(db);
                var settings = repo.GetSettings();
                settings.ThemeMode = ThemeMode.Dark;
                settings.Use24HourFormat = true;
                settings.WebhooksEnabled = true;
                settings.DefaultWebhookUrl = "https://example.com/hook";
                repo.SaveSettings(settings);
            }

            using (var db = new FocusForgeDbContext(options))
            {
                var repo = new SettingsRepository(db);
                var settings = repo.GetSettings();
                Assert.Equal(ThemeMode.Dark, settings.ThemeMode);
                Assert.True(settings.Use24HourFormat);
                Assert.True(settings.WebhooksEnabled);
                Assert.Equal("https://example.com/hook", settings.DefaultWebhookUrl);
            }
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(dbPath))
                File.Delete(dbPath);
        }
    }
}
