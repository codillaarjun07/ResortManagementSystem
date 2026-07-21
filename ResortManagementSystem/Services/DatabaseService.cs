using System.IO;
using ResortManagementSystem.Data;

namespace ResortManagementSystem.Services;

public class DatabaseService
{
    public string DatabasePath { get; }
    public string ConnectionString { get; }

    public DatabaseService()
    {
        string appFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ResortManagementSystem");

        Directory.CreateDirectory(appFolder);

        DatabasePath = Path.Combine(appFolder, "resort.db");
        ConnectionString = $"Data Source={DatabasePath}";
    }

    public void InitializeDatabase()
    {
        DatabaseInitializer initializer = new(ConnectionString);
        initializer.Initialize();
    }
}
