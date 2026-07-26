using System.IO;
using ResortManagementSystem.Data;
using ResortManagementSystem.DataAccess;
using ResortManagementSystem.Models;

namespace ResortManagementSystem.Services;

public sealed class DatabaseService
{
    private readonly ConnectionSettingsService _settingsService = new();

    public static DatabaseProviderKind ActiveProvider { get; private set; } = DatabaseProviderKind.SQLite;
    public static string StartupWarning { get; private set; } = string.Empty;
    public static bool IsUsingFallbackToLocal { get; private set; }

    public string DatabasePath { get; }
    public string LocalConnectionString { get; }

    public DatabaseService()
    {
        string appFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ResortManagementSystem");
        Directory.CreateDirectory(appFolder);

        DatabasePath = Path.Combine(appFolder, "resort.db");
        LocalConnectionString = $"Data Source={DatabasePath}";
    }

    public string ConnectionString
    {
        get
        {
            if (ActiveProvider == DatabaseProviderKind.MySql)
            {
                ConnectionSettings settings = _settingsService.Load();
                return _settingsService.BuildMySqlConnectionString(settings);
            }

            return LocalConnectionString;
        }
    }

    public void InitializeDatabase()
    {
        StartupWarning = string.Empty;
        IsUsingFallbackToLocal = false;

        // Local SQLite is always initialized because it stores machine-level preferences
        // and is also the safe fallback when the online database is unavailable.
        DatabaseInitializer localInitializer = new(LocalConnectionString);
        localInitializer.Initialize();

        ConnectionSettings settings = _settingsService.Load();
        if (!settings.UsesMySql)
        {
            ActiveProvider = DatabaseProviderKind.SQLite;
            return;
        }

        try
        {
            string connectionString = _settingsService.BuildMySqlConnectionString(settings);
            MySqlDatabaseInitializer initializer = new(connectionString);
            initializer.Initialize();
            ActiveProvider = DatabaseProviderKind.MySql;
        }
        catch (Exception ex)
        {
            ActiveProvider = DatabaseProviderKind.SQLite;
            IsUsingFallbackToLocal = true;
            StartupWarning =
                "The saved online MySQL connection could not be opened. " +
                "The application is using Local for this session.\n\n" + ex.Message;
        }
    }

    public static string DescribeActiveConnection()
    {
        if (ActiveProvider == DatabaseProviderKind.MySql)
        {
            ConnectionSettings settings = new ConnectionSettingsService().Load();
            return $"Online MySQL - {settings.MySql.Host}:{settings.MySql.Port}/{settings.MySql.Database}";
        }

        return IsUsingFallbackToLocal
            ? "Local - fallback because the online connection was unavailable"
            : "Local";
    }
}
