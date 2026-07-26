using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MySqlConnector;
using ResortManagementSystem.Models;

namespace ResortManagementSystem.Services;

public sealed class ConnectionSettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public string AppFolder { get; }
    public string SettingsPath { get; }

    public ConnectionSettingsService()
    {
        AppFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ResortManagementSystem");
        Directory.CreateDirectory(AppFolder);
        SettingsPath = Path.Combine(AppFolder, "connection-settings.json");
    }

    public ConnectionSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsPath))
            {
                return new ConnectionSettings();
            }

            string json = File.ReadAllText(SettingsPath);
            return JsonSerializer.Deserialize<ConnectionSettings>(json, JsonOptions) ?? new ConnectionSettings();
        }
        catch
        {
            return new ConnectionSettings();
        }
    }

    public void Save(ConnectionSettings settings, string plainPassword)
    {
        settings.MySql.EncryptedPassword = Protect(plainPassword);
        string json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(SettingsPath, json);
    }

    public string GetPlainPassword(ConnectionSettings settings)
    {
        return Unprotect(settings.MySql.EncryptedPassword);
    }

    public string BuildMySqlConnectionString(
        ConnectionSettings settings,
        string? plainPassword = null)
    {
        string password = plainPassword ?? GetPlainPassword(settings);
        MySqlConnectionStringBuilder builder = new()
        {
            Server = settings.MySql.Host.Trim(),
            Port = settings.MySql.Port == 0 ? 3306u : settings.MySql.Port,
            Database = settings.MySql.Database.Trim(),
            UserID = settings.MySql.Username.Trim(),
            Password = password,
            CharacterSet = "utf8mb4",
            SslMode = settings.MySql.UseSsl ? MySqlSslMode.Required : MySqlSslMode.None,
            ConnectionTimeout = 10,
            DefaultCommandTimeout = 30,
            Pooling = true,
            PersistSecurityInfo = false
        };

        return builder.ConnectionString;
    }

    public async Task TestMySqlConnectionAsync(
        ConnectionSettings settings,
        string plainPassword,
        CancellationToken cancellationToken = default)
    {
        ValidateMySql(settings, plainPassword);
        await using MySqlConnection connection = new(BuildMySqlConnectionString(settings, plainPassword));
        await connection.OpenAsync(cancellationToken);
        await using MySqlCommand command = new("SELECT 1;", connection);
        await command.ExecuteScalarAsync(cancellationToken);
    }

    public static void ValidateMySql(ConnectionSettings settings, string plainPassword)
    {
        if (string.IsNullOrWhiteSpace(settings.MySql.Host))
            throw new InvalidOperationException("MySQL host is required.");
        if (settings.MySql.Port == 0)
            throw new InvalidOperationException("MySQL port must be greater than zero.");
        if (string.IsNullOrWhiteSpace(settings.MySql.Database))
            throw new InvalidOperationException("MySQL database name is required.");
        if (string.IsNullOrWhiteSpace(settings.MySql.Username))
            throw new InvalidOperationException("MySQL username is required.");
        if (string.IsNullOrEmpty(plainPassword))
            throw new InvalidOperationException("MySQL password is required.");
    }

    private static string Protect(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        byte[] protectedBytes = ProtectedData.Protect(
            Encoding.UTF8.GetBytes(value),
            optionalEntropy: null,
            DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(protectedBytes);
    }

    private static string Unprotect(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        try
        {
            byte[] bytes = Convert.FromBase64String(value);
            byte[] clearBytes = ProtectedData.Unprotect(
                bytes,
                optionalEntropy: null,
                DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(clearBytes);
        }
        catch
        {
            return string.Empty;
        }
    }
}
