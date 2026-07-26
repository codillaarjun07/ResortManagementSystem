using System.IO;
using System.Globalization;
using System.Text;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using ResortManagementSystem.DataAccess;

namespace ResortManagementSystem.Services;

public sealed class DatabaseBackupService
{
    public async Task CreateBackupAsync(string destinationPath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(destinationPath))
        {
            throw new ArgumentException("A backup destination is required.", nameof(destinationPath));
        }

        string? directory = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        if (DatabaseService.ActiveProvider == DatabaseProviderKind.MySql)
        {
            await CreateMySqlDumpAsync(destinationPath, cancellationToken);
            return;
        }

        await Task.Run(() => CreateSqliteBackup(destinationPath), cancellationToken);
    }

    private static void CreateSqliteBackup(string destinationPath)
    {
        DatabaseService databaseService = new();
        string sourcePath = Path.GetFullPath(databaseService.DatabasePath);
        string targetPath = Path.GetFullPath(destinationPath);
        if (sourcePath.Equals(targetPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Choose a backup path different from the active SQLite database file.");
        }

        if (File.Exists(destinationPath))
        {
            File.Delete(destinationPath);
        }

        using SqliteConnection source = new(databaseService.LocalConnectionString);
        using SqliteConnection destination = new($"Data Source={destinationPath}");
        source.Open();
        destination.Open();
        source.BackupDatabase(destination);
    }

    private static async Task CreateMySqlDumpAsync(
        string destinationPath,
        CancellationToken cancellationToken)
    {
        DatabaseService databaseService = new();
        await using MySqlConnection connection = new(databaseService.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        List<string> tables = [];
        await using (MySqlCommand tableCommand = new(
            "SELECT TABLE_NAME FROM information_schema.tables " +
            "WHERE table_schema = DATABASE() AND TABLE_TYPE = 'BASE TABLE' ORDER BY TABLE_NAME;",
            connection))
        await using (MySqlDataReader tableReader = await tableCommand.ExecuteReaderAsync(cancellationToken))
        {
            while (await tableReader.ReadAsync(cancellationToken))
            {
                tables.Add(tableReader.GetString(0));
            }
        }

        StringBuilder dump = new();
        dump.AppendLine("-- Resort Management System MySQL backup");
        dump.AppendLine($"-- Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        dump.AppendLine("SET NAMES utf8mb4;");
        dump.AppendLine("SET FOREIGN_KEY_CHECKS = 0;");
        dump.AppendLine();

        foreach (string table in tables)
        {
            string quotedTable = QuoteIdentifier(table);
            dump.AppendLine($"DROP TABLE IF EXISTS {quotedTable};");

            await using (MySqlCommand createCommand = new($"SHOW CREATE TABLE {quotedTable};", connection))
            await using (MySqlDataReader createReader = await createCommand.ExecuteReaderAsync(cancellationToken))
            {
                if (await createReader.ReadAsync(cancellationToken))
                {
                    dump.AppendLine(createReader.GetString(1) + ";");
                }
            }

            await using MySqlCommand dataCommand = new($"SELECT * FROM {quotedTable};", connection)
            {
                CommandTimeout = 120
            };
            await using MySqlDataReader reader = await dataCommand.ExecuteReaderAsync(cancellationToken);

            List<string> columnNames = [];
            for (int index = 0; index < reader.FieldCount; index++)
            {
                columnNames.Add(QuoteIdentifier(reader.GetName(index)));
            }

            while (await reader.ReadAsync(cancellationToken))
            {
                List<string> values = [];
                for (int index = 0; index < reader.FieldCount; index++)
                {
                    values.Add(FormatSqlValue(reader.GetValue(index)));
                }

                dump.Append("INSERT INTO ")
                    .Append(quotedTable)
                    .Append(" (")
                    .Append(string.Join(", ", columnNames))
                    .Append(") VALUES (")
                    .Append(string.Join(", ", values))
                    .AppendLine(");");
            }

            dump.AppendLine();
        }

        dump.AppendLine("SET FOREIGN_KEY_CHECKS = 1;");
        await File.WriteAllTextAsync(destinationPath, dump.ToString(), Encoding.UTF8, cancellationToken);
    }

    private static string QuoteIdentifier(string identifier) =>
        "`" + identifier.Replace("`", "``", StringComparison.Ordinal) + "`";

    private static string FormatSqlValue(object value)
    {
        if (value is null or DBNull)
        {
            return "NULL";
        }

        return value switch
        {
            byte[] bytes => "X'" + Convert.ToHexString(bytes) + "'",
            bool boolean => boolean ? "1" : "0",
            DateTime dateTime => $"'{dateTime:yyyy-MM-dd HH:mm:ss.ffffff}'",
            TimeSpan time => $"'{time.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture)}'",
            sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal =>
                Convert.ToString(value, CultureInfo.InvariantCulture) ?? "0",
            _ => "'" + MySqlHelper.EscapeString(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty) + "'"
        };
    }
}
