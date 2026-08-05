using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ResortManagementSystem.Data;
using ResortManagementSystem.DataAccess;
using ResortManagementSystem.Models;
using ResortManagementSystem.Services;

namespace ResortManagementSystem.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly AppSettingsRepository _appSettingsRepository = new();
    private readonly ConnectionSettingsService _connectionSettingsService = new();
    private readonly DatabaseBackupService _backupService = new();
    private readonly SqliteToMySqlMigrationService _migrationService = new();
    private readonly EmailSettingsService _emailSettingsService = new();
    private readonly GuestNotificationEmailService _emailService = new();
    private readonly Action? _logoChanged;
    private bool _syncingMode;

    [ObservableProperty] private string appLogoPath = string.Empty;
    [ObservableProperty] private bool hasAppLogo;
    [ObservableProperty] private string statusMessage = string.Empty;
    [ObservableProperty] private string loginBackgroundPath = string.Empty;
    [ObservableProperty] private bool hasLoginBackground;
    [ObservableProperty] private string backgroundStatusMessage = string.Empty; // LANDING_LOGIN_PATCH_V1

    [ObservableProperty] private bool isLocalMode = true;
    [ObservableProperty] private bool isOnlineMode;
    [ObservableProperty] private string mySqlHost = string.Empty;
    [ObservableProperty] private string mySqlPortText = "3306";
    [ObservableProperty] private string mySqlDatabase = string.Empty;
    [ObservableProperty] private string mySqlUsername = string.Empty;
    [ObservableProperty] private string mySqlPassword = string.Empty;
    [ObservableProperty] private bool mySqlUseSsl;
    [ObservableProperty] private string connectionStatusMessage = string.Empty;
    [ObservableProperty] private string backupStatusMessage = string.Empty;
    [ObservableProperty] private string migrationStatusMessage = string.Empty;
    [ObservableProperty] private bool isBusy;

    [ObservableProperty] private string smtpHost = string.Empty;
    [ObservableProperty] private string smtpPortText = "587";
    [ObservableProperty] private string smtpUsername = string.Empty;
    [ObservableProperty] private string smtpPassword = string.Empty;
    [ObservableProperty] private string smtpFromEmail = string.Empty;
    [ObservableProperty] private string smtpFromName = "Resort Management System";
    [ObservableProperty] private bool smtpEnableSsl = true;
    [ObservableProperty] private string testEmailAddress = string.Empty;
    [ObservableProperty] private string emailStatusMessage = string.Empty;

    public SettingsViewModel() : this(null) { }

    public SettingsViewModel(Action? logoChanged)
    {
        _logoChanged = logoChanged;
        LoadSettings();
    }

    public string ActiveConnectionText => DatabaseService.DescribeActiveConnection();
    public bool IsActiveOnline => DatabaseService.ActiveProvider == DatabaseProviderKind.MySql;
    public string BackupExtension => IsActiveOnline ? ".sql" : ".db";
    public string BackupFilter => IsActiveOnline
        ? "MySQL SQL Backup (*.sql)|*.sql"
        : "SQLite Database Backup (*.db)|*.db";
    public string BackupDefaultFileName => $"ResortBackup_{DateTime.Now:yyyyMMdd_HHmmss}{BackupExtension}";

    partial void OnAppLogoPathChanged(string value)
        => HasAppLogo = !string.IsNullOrWhiteSpace(value) && File.Exists(value);
    partial void OnLoginBackgroundPathChanged(string value)
    {
        HasLoginBackground = !string.IsNullOrWhiteSpace(value) && File.Exists(value);
    }


    partial void OnIsLocalModeChanged(bool value)
    {
        if (_syncingMode || !value) return;
        _syncingMode = true;
        IsOnlineMode = false;
        _syncingMode = false;
    }

    partial void OnIsOnlineModeChanged(bool value)
    {
        if (_syncingMode || !value) return;
        _syncingMode = true;
        IsLocalMode = false;
        _syncingMode = false;
    }

    [RelayCommand]
    private void SaveSettings()
    {
        _appSettingsRepository.SetAppLogoPath(AppLogoPath);
        StatusMessage = "Branding settings saved.";
        _logoChanged?.Invoke();
    }

    [RelayCommand]
    private void RemoveLogo()
    {
        AppLogoPath = string.Empty;
        _appSettingsRepository.RemoveAppLogo();
        StatusMessage = "Logo removed.";
        _logoChanged?.Invoke();
    }
    [RelayCommand]
    private void SaveLoginBackground()
    {
        if (string.IsNullOrWhiteSpace(LoginBackgroundPath) || !File.Exists(LoginBackgroundPath))
        {
            BackgroundStatusMessage = "Select a valid background image first.";
            return;
        }

        _appSettingsRepository.SetLoginBackgroundPath(LoginBackgroundPath);
        BackgroundStatusMessage = "Login background saved. It will appear the next time the login window opens.";
    }

    [RelayCommand]
    private void RemoveLoginBackground()
    {
        LoginBackgroundPath = string.Empty;
        _appSettingsRepository.RemoveLoginBackground();
        BackgroundStatusMessage = "Login background removed. The landing page will use its built-in fallback design.";
    }


    [RelayCommand]
    private async Task TestConnection()
    {
        if (IsBusy) return;
        IsBusy = true;
        ConnectionStatusMessage = "Testing connection...";
        try
        {
            if (IsLocalMode)
            {
                await Task.Run(() =>
                {
                    DatabaseService databaseService = new();
                    new DatabaseInitializer(databaseService.LocalConnectionString).Initialize();
                });
                ConnectionStatusMessage = "Local connection is working.";
            }
            else
            {
                ConnectionSettings settings = BuildConnectionSettings();
                await _connectionSettingsService.TestMySqlConnectionAsync(settings, MySqlPassword);
                ConnectionStatusMessage = "Online MySQL connection is working.";
            }
        }
        catch (Exception ex)
        {
            ConnectionStatusMessage = "Connection failed: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SaveConnection()
    {
        if (IsBusy) return;
        IsBusy = true;
        ConnectionStatusMessage = "Saving connection settings...";
        try
        {
            ConnectionSettings settings = BuildConnectionSettings();
            if (settings.UsesMySql)
                await _connectionSettingsService.TestMySqlConnectionAsync(settings, MySqlPassword);

            _connectionSettingsService.Save(settings, MySqlPassword);
            ConnectionStatusMessage = "Connection settings saved. Restart the application to apply the selected mode.";
        }
        catch (Exception ex)
        {
            ConnectionStatusMessage = "Could not save connection: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task MigrateLocalToMySql()
    {
        if (IsBusy) return;
        IsBusy = true;
        MigrationStatusMessage = "Preparing MySQL schema...";
        try
        {
            ConnectionSettings settings = BuildConnectionSettings(forceOnline: true);
            await _connectionSettingsService.TestMySqlConnectionAsync(settings, MySqlPassword);
            Progress<string> progress = new(message => MigrationStatusMessage = message);
            MigrationResult result = await _migrationService.MigrateAsync(settings, MySqlPassword, progress);
            MigrationStatusMessage = result.Summary;
        }
        catch (Exception ex)
        {
            MigrationStatusMessage = "Migration failed: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void SaveEmailSettings()
    {
        try
        {
            EmailSettings settings = BuildEmailSettings();
            GuestNotificationEmailService.Validate(settings, SmtpPassword, TestEmailAddress.Length > 0 ? TestEmailAddress : settings.FromEmail);
            _emailSettingsService.Save(settings, SmtpPassword);
            EmailStatusMessage = "Email notification settings saved.";
        }
        catch (Exception ex)
        {
            EmailStatusMessage = "Could not save email settings: " + ex.Message;
        }
    }

    [RelayCommand]
    private async Task TestEmailSettings()
    {
        if (IsBusy) return;
        IsBusy = true;
        EmailStatusMessage = "Sending test email...";
        try
        {
            EmailSettings settings = BuildEmailSettings();
            string recipient = InputSanitizer.Email(TestEmailAddress);
            await _emailService.SendTestAsync(settings, SmtpPassword, recipient);
            EmailStatusMessage = "Test email sent successfully.";
        }
        catch (Exception ex)
        {
            EmailStatusMessage = "Email test failed: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task CreateBackupAsync(string destinationPath)
    {
        if (IsBusy) return;
        IsBusy = true;
        BackupStatusMessage = "Creating backup...";
        try
        {
            await _backupService.CreateBackupAsync(destinationPath);
            BackupStatusMessage = "Backup created: " + destinationPath;
        }
        catch (Exception ex)
        {
            BackupStatusMessage = "Backup failed: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void SetLogoPath(string logoPath)
    {
        AppLogoPath = logoPath;
        StatusMessage = "Logo ready to save.";
    }
    public void SetLoginBackgroundPath(string backgroundPath)
    {
        LoginBackgroundPath = backgroundPath;
        BackgroundStatusMessage = "Background preview ready. Click Save Login Background to apply it.";
    }


    public void SetMySqlPassword(string password) => MySqlPassword = password;
    public void SetSmtpPassword(string password) => SmtpPassword = password;

    private void LoadSettings()
    {
        string logoPath = _appSettingsRepository.GetAppLogoPath();
        AppLogoPath = File.Exists(logoPath) ? logoPath : string.Empty;

        string backgroundPath = _appSettingsRepository.GetLoginBackgroundPath();
        LoginBackgroundPath = File.Exists(backgroundPath) ? backgroundPath : string.Empty;

        ConnectionSettings settings = _connectionSettingsService.Load();
        _syncingMode = true;
        IsOnlineMode = settings.UsesMySql;
        IsLocalMode = !settings.UsesMySql;
        _syncingMode = false;
        MySqlHost = settings.MySql.Host;
        MySqlPortText = (settings.MySql.Port == 0 ? 3306u : settings.MySql.Port).ToString();
        MySqlDatabase = settings.MySql.Database;
        MySqlUsername = settings.MySql.Username;
        MySqlPassword = _connectionSettingsService.GetPlainPassword(settings);
        MySqlUseSsl = settings.MySql.UseSsl;

        EmailSettings email = _emailSettingsService.Load();
        SmtpHost = email.Host;
        SmtpPortText = (email.Port <= 0 ? 587 : email.Port).ToString();
        SmtpUsername = email.Username;
        SmtpPassword = _emailSettingsService.GetPlainPassword(email);
        SmtpFromEmail = email.FromEmail;
        SmtpFromName = email.FromName;
        SmtpEnableSsl = email.EnableSsl;
        TestEmailAddress = email.FromEmail;

        OnPropertyChanged(nameof(ActiveConnectionText));
        OnPropertyChanged(nameof(IsActiveOnline));
        OnPropertyChanged(nameof(BackupExtension));
        OnPropertyChanged(nameof(BackupFilter));
        OnPropertyChanged(nameof(BackupDefaultFileName));
    }

    private ConnectionSettings BuildConnectionSettings(bool forceOnline = false)
    {
        bool needsOnlineValues = forceOnline || IsOnlineMode;
        uint port = 3306;
        if (!string.IsNullOrWhiteSpace(MySqlPortText))
        {
            if (!uint.TryParse(MySqlPortText.Trim(), out port) || port == 0 || port > 65535)
                throw new InvalidOperationException("MySQL port must be a number from 1 to 65535.");
        }
        else if (needsOnlineValues)
        {
            throw new InvalidOperationException("MySQL port is required.");
        }

        return new ConnectionSettings
        {
            Mode = forceOnline || IsOnlineMode ? "Online" : "Local",
            MySql = new MySqlConnectionOptions
            {
                Host = MySqlHost.Trim(),
                Port = port,
                Database = MySqlDatabase.Trim(),
                Username = MySqlUsername.Trim(),
                UseSsl = MySqlUseSsl
            }
        };
    }

    private EmailSettings BuildEmailSettings()
    {
        if (!int.TryParse(SmtpPortText.Trim(), out int port) || port is < 1 or > 65535)
            throw new InvalidOperationException("SMTP port must be a number from 1 to 65535.");

        return new EmailSettings
        {
            Host = InputSanitizer.SingleLine(SmtpHost, 255),
            Port = port,
            Username = InputSanitizer.SingleLine(SmtpUsername, 255),
            FromEmail = InputSanitizer.Email(SmtpFromEmail),
            FromName = InputSanitizer.SingleLine(SmtpFromName, 150),
            EnableSsl = SmtpEnableSsl
        };
    }
}
