using System.IO;
using MySqlConnector;

namespace ResortManagementSystem.Data;

public sealed class MySqlDatabaseInitializer
{
    private readonly string _connectionString;

    public MySqlDatabaseInitializer(string connectionString)
    {
        _connectionString = connectionString;
    }

    public void Initialize()
    {
        string migrationFolder = ResolveMigrationFolder();
        using MySqlConnection connection = new(_connectionString);
        connection.Open();

        using (MySqlCommand history = new(
                   """
                   CREATE TABLE IF NOT EXISTS SchemaMigrations (
                       Version VARCHAR(255) NOT NULL PRIMARY KEY,
                       AppliedAt DATETIME NOT NULL
                   ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
                   """,
                   connection))
        {
            history.ExecuteNonQuery();
        }

        foreach (string file in Directory.GetFiles(migrationFolder, "*.sql").OrderBy(Path.GetFileName))
        {
            string version = Path.GetFileName(file);
            if (IsApplied(connection, version)) continue;

            string script = File.ReadAllText(file);
            foreach (string statement in SplitStatements(script))
            {
                using MySqlCommand command = new(statement, connection) { CommandTimeout = 60 };
                command.ExecuteNonQuery();
            }

            using MySqlCommand record = new(
                "INSERT INTO SchemaMigrations (Version, AppliedAt) VALUES (@version, UTC_TIMESTAMP());",
                connection);
            record.Parameters.AddWithValue("@version", version);
            record.ExecuteNonQuery();
        }
    }

    private static bool IsApplied(MySqlConnection connection, string version)
    {
        using MySqlCommand command = new(
            "SELECT COUNT(*) FROM SchemaMigrations WHERE Version = @version;",
            connection);
        command.Parameters.AddWithValue("@version", version);
        return Convert.ToInt32(command.ExecuteScalar() ?? 0) > 0;
    }

    private static string ResolveMigrationFolder()
    {
        string outputPath = Path.Combine(AppContext.BaseDirectory, "Database", "MySql");
        if (Directory.Exists(outputPath)) return outputPath;

        string developmentPath = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "Database", "MySql"));
        if (Directory.Exists(developmentPath)) return developmentPath;

        throw new DirectoryNotFoundException($"MySQL migration folder was not found: {outputPath}");
    }

    private static IEnumerable<string> SplitStatements(string script)
    {
        string withoutBom = script.TrimStart('\uFEFF');
        foreach (string part in withoutBom.Split(';'))
        {
            string statement = part.Trim();
            if (string.IsNullOrWhiteSpace(statement)) continue;
            yield return statement + ";";
        }
    }
}
