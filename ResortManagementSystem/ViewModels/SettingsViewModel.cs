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
    private readonly Action? _logoChanged;
    private bool _syncingMode;

    [ObservableProperty] private string appLogoPath = string.Empty;
    [ObservableProperty] private bool hasAppLogo;
    [ObservableProperty] private string statusMessage = string.Empty;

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

    public SettingsViewModel()
        : this(null)
    {
    }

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
    public string BackupDefaultFileName =>
        $"ResortBackup_{DateTime.Now:yyyyMMdd_HHmmss}{BackupExtension}";

    partial void OnAppLogoPathChanged(string value)
    {
        HasAppLogo = !string.IsNullOrWhiteSpace(value) && File.Exists(value);
    }

    partial void OnIsLocalModeChanged(bool value)
    {
        if (_syncingMode || !value)
        {
            return;
        }

        _syncingMode = true;
        IsOnlineMode = false;
        _syncingMode = false;
    }

    partial void OnIsOnlineModeChanged(bool value)
    {
        if (_syncingMode || !value)
        {
            return;
        }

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
    private async Task TestConnection()
    {
        if (IsBusy)
        {
            return;
        }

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
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ConnectionStatusMessage = "Saving connection settings...";
        try
        {
            ConnectionSettings settings = BuildConnectionSettings();
            if (settings.UsesMySql)
            {
                await _connectionSettingsService.TestMySqlConnectionAsync(settings, MySqlPassword);
            }

            _connectionSettingsService.Save(settings, MySqlPassword);
            ConnectionStatusMessage =
                "Connection settings saved. Restart the application to apply the selected mode.";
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
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        MigrationStatusMessage = "Preparing MySQL schema...";
        try
        {
            ConnectionSettings settings = BuildConnectionSettings(forceOnline: true);
            await _connectionSettingsService.TestMySqlConnectionAsync(settings, MySqlPassword);

            Progress<string> progress = new(message => MigrationStatusMessage = message);
            MigrationResult result = await _migrationService.MigrateAsync(
                settings,
                MySqlPassword,
                progress);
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

    public async Task CreateBackupAsync(string destinationPath)
    {
        if (IsBusy)
        {
            return;
        }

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

    public void SetMySqlPassword(string password)
    {
        MySqlPassword = password;
    }

    private void LoadSettings()
    {
        string logoPath = _appSettingsRepository.GetAppLogoPath();
        AppLogoPath = File.Exists(logoPath) ? logoPath : string.Empty;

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
            {
                throw new InvalidOperationException("MySQL port must be a number from 1 to 65535.");
            }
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
}
