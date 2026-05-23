using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

public static class Database
{
    public static void ConfigureDatabase(IServiceCollection services)
    {
        // ✅ Register SQLite Database
        // Note: The database path can be adjusted based on your application's needs.
        // You can use the CommonApplicationData folder for shared access across users. Service will fail if user doesnt have neccesary permissions to access %PROGRAMDATA%.
        // Uncomment the line below if you want to use CommonApplicationData instead of LocalApplicationData

        //var dbDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "MultiEIDScan");

        // You can use the local application data folder for user-specific access. Each user will have their own database file.
        // Uncomment the line below if you want to use LocalApplicationData instead of CommonApplicationData.
        var dbDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MultiEIDScan");
        LoggerHelper.Log("DB located at: " + dbDirectory);
        Directory.CreateDirectory(dbDirectory); // Ensure the directory exists
        var dbPath = Path.Combine(dbDirectory, "database.db");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlite($"Data Source={dbPath}")
        );

        // Original code, commented out for reference, database was within the application base directory. Can cause access issues if the application is run as a service or from a different user context.
        //var dbPath = Path.Combine(AppContext.BaseDirectory, "database.db");

        //services.AddDbContext<ApplicationDbContext>(options =>
        //    options.UseSqlite($"Data Source={dbPath}")
        //);
    }

    public static void ApplyMigrations(IServiceProvider serviceProvider)
    {
        using (var scope = serviceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            // ✅ Ensure database is created and migrations are applied
            dbContext.Database.Migrate();
        }
    }
}
