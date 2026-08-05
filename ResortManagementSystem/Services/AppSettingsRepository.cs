using Microsoft.Data.Sqlite;

namespace ResortManagementSystem.Services;

public class AppSettingsRepository
{
    private readonly string _connectionString;
    private const string AppLogoPathKey = "AppLogoPath";
    private const string LoginBackgroundPathKey = "LoginBackgroundPath"; // LANDING_LOGIN_PATCH_V1

    public AppSettingsRepository()
    {
        DatabaseService databaseService = new();
        _connectionString = databaseService.LocalConnectionString;
    }

    public string GetSetting(string key)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT Value FROM AppSettings WHERE Key = $key LIMIT 1;";
        command.Parameters.AddWithValue("$key", key);

        return Convert.ToString(command.ExecuteScalar()) ?? string.Empty;
    }

    public void SetSetting(string key, string value)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO AppSettings (Key, Value)
            VALUES ($key, $value)
            ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value;
            """;
        command.Parameters.AddWithValue("$key", key);
        command.Parameters.AddWithValue("$value", value);
        command.ExecuteNonQuery();
    }

    public string GetAppLogoPath()
    {
        return GetSetting(AppLogoPathKey);
    }

    public void SetAppLogoPath(string path)
    {
        SetSetting(AppLogoPathKey, path);
    }

    public void RemoveAppLogo()
    {
        SetSetting(AppLogoPathKey, string.Empty);
    }


    public string GetLoginBackgroundPath()
    {
        return GetSetting(LoginBackgroundPathKey);
    }

    public void SetLoginBackgroundPath(string path)
    {
        SetSetting(LoginBackgroundPathKey, path);
    }

    public void RemoveLoginBackground()
    {
        SetSetting(LoginBackgroundPathKey, string.Empty);
    }
}
