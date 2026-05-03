#nullable enable

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using System.IO;

namespace FocusForge.App.Data;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<FocusForgeDbContext>
{
    public FocusForgeDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<FocusForgeDbContext>();

        var dir = Path.GetDirectoryName(FocusForgeDbContext.DatabasePath)!;
        Directory.CreateDirectory(dir);
        optionsBuilder.UseSqlite($"Data Source={FocusForgeDbContext.DatabasePath}");

        return new FocusForgeDbContext(optionsBuilder.Options);
    }
}
