using System.IO;
using MySqlConnector;

namespace ResortManagementSystem.Data;

public sealed class MySqlDatabaseInitializer
{
    private const string MigrationFileName = "001_create_resort_management_schema.sql";
    private readonly string _connectionString;

    public MySqlDatabaseInitializer(string connectionString)
    {
        _connectionString = connectionString;
    }

    public void Initialize()
    {
        string script = File.ReadAllText(ResolveMigrationPath());

        using MySqlConnection connection = new(_connectionString);
        connection.Open();

        foreach (string statement in SplitStatements(script))
        {
            using MySqlCommand command = new(statement, connection)
            {
                CommandTimeout = 60
            };
            command.ExecuteNonQuery();
        }
    }

    private static string ResolveMigrationPath()
    {
        string outputPath = Path.Combine(
            AppContext.BaseDirectory,
            "Database",
            "MySql",
            MigrationFileName);
        if (File.Exists(outputPath))
        {
            return outputPath;
        }

        string developmentPath = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "Database",
            "MySql",
            MigrationFileName));
        if (File.Exists(developmentPath))
        {
            return developmentPath;
        }

        throw new FileNotFoundException(
            $"MySQL migration file was not found: {MigrationFileName}",
            outputPath);
    }

    private static IEnumerable<string> SplitStatements(string script)
    {
        string withoutBom = script.TrimStart('\uFEFF');
        foreach (string part in withoutBom.Split(';'))
        {
            string statement = part.Trim();
            if (string.IsNullOrWhiteSpace(statement))
            {
                continue;
            }

            // A trailing semicolon is optional for MySqlCommand, but keeping it
            // makes logged SQL easier to copy into phpMyAdmin when debugging.
            yield return statement + ";";
        }
    }
}
