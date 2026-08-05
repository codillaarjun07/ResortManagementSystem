using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ResortManagementSystem.Models;

namespace ResortManagementSystem.Services;

public sealed class EmailSettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _settingsPath;

    public EmailSettingsService()
    {
        string appFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ResortManagementSystem");
        Directory.CreateDirectory(appFolder);
        _settingsPath = Path.Combine(appFolder, "email-settings.json");
    }

    public EmailSettings Load()
    {
        try
        {
            if (!File.Exists(_settingsPath)) return new EmailSettings();
            return JsonSerializer.Deserialize<EmailSettings>(File.ReadAllText(_settingsPath), JsonOptions)
                   ?? new EmailSettings();
        }
        catch
        {
            return new EmailSettings();
        }
    }

    public void Save(EmailSettings settings, string plainPassword)
    {
        settings.EncryptedPassword = Protect(plainPassword);
        File.WriteAllText(_settingsPath, JsonSerializer.Serialize(settings, JsonOptions));
    }

    public string GetPlainPassword(EmailSettings settings)
        => Unprotect(settings.EncryptedPassword);

    private static string Protect(string value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        byte[] bytes = ProtectedData.Protect(
            Encoding.UTF8.GetBytes(value),
            optionalEntropy: null,
            DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(bytes);
    }

    private static string Unprotect(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        try
        {
            byte[] bytes = Convert.FromBase64String(value);
            byte[] clear = ProtectedData.Unprotect(bytes, null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(clear);
        }
        catch
        {
            return string.Empty;
        }
    }
}
