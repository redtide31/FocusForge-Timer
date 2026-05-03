#nullable enable

using FocusForge.App.Models;

namespace FocusForge.App.Data;

public class SettingsRepository
{
    private readonly FocusForgeDbContext _db;

    public SettingsRepository(FocusForgeDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Returns the single AppSettings row, creating it if it does not exist.
    /// </summary>
    public AppSettings GetSettings()
    {
        var settings = _db.AppSettings.Find(1);
        if (settings is null)
        {
            settings = new AppSettings { Id = 1 };
            _db.AppSettings.Add(settings);
            _db.SaveChanges();
        }
        return settings;
    }

    /// <summary>
    /// Persists changes to the given AppSettings instance.
    /// </summary>
    public void SaveSettings(AppSettings settings)
    {
        var existing = _db.AppSettings.Find(settings.Id);
        if (existing is null)
        {
            _db.AppSettings.Add(settings);
        }
        else
        {
            _db.Entry(existing).CurrentValues.SetValues(settings);
        }
        _db.SaveChanges();
    }
}
