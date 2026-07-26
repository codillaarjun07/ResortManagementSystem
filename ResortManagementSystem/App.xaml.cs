using System.Windows;
using ResortManagementSystem.Services;
using ResortManagementSystem.Views;

namespace ResortManagementSystem;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DatabaseService databaseService = new();
        databaseService.InitializeDatabase();
        ThemeService.Initialize();

        if (!string.IsNullOrWhiteSpace(DatabaseService.StartupWarning))
        {
            MessageBox.Show(
                DatabaseService.StartupWarning,
                "Database Connection",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        LoginWindow loginWindow = new();
        loginWindow.Show();
    }
}
