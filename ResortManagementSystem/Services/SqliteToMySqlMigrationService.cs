using Microsoft.Data.Sqlite;
using MySqlConnector;
using ResortManagementSystem.Data;
using ResortManagementSystem.Models;

namespace ResortManagementSystem.Services;

public sealed class SqliteToMySqlMigrationService
{
    private static readonly string[] TableOrder =
    [
        "Rooms",
        "Guests",
        "Users",
        "FoodPackages",
        "Bookings",
        "Reservations",
        "Payments",
        "FoodCartItems",
        "FoodOrders",
        "FoodOrderItems",
        "FoodPayments",
        "AppSettings"
    ];

    private readonly ConnectionSettingsService _settingsService = new();

    public Task<MigrationResult> MigrateAsync(
        ConnectionSettings settings,
        string plainPassword,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(
            () => MigrateCore(settings, plainPassword, progress, cancellationToken),
            cancellationToken);
    }

    private MigrationResult MigrateCore(
        ConnectionSettings settings,
        string plainPassword,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        ConnectionSettingsService.ValidateMySql(settings, plainPassword);
        DatabaseService databaseService = new();
        new DatabaseInitializer(databaseService.LocalConnectionString).Initialize();

        string mySqlConnectionString = _settingsService.BuildMySqlConnectionString(settings, plainPassword);
        new MySqlDatabaseInitializer(mySqlConnectionString).Initialize();

        using SqliteConnection source = new(databaseService.LocalConnectionString);
        using MySqlConnection destination = new(mySqlConnectionString);
        source.Open();
        destination.Open();

        using MySqlCommand disableForeignKeys = new("SET FOREIGN_KEY_CHECKS = 0;", destination);
        disableForeignKeys.ExecuteNonQuery();

        Dictionary<string, int> migratedCounts = new(StringComparer.OrdinalIgnoreCase);
        try
        {
            using MySqlTransaction transaction = destination.BeginTransaction();
            foreach (string table in TableOrder)
            {
                cancellationToken.ThrowIfCancellationRequested();
                progress?.Report($"Migrating {table}...");
                int count = MigrateTable(source, destination, transaction, table, cancellationToken);
                migratedCounts[table] = count;
            }

            transaction.Commit();
        }
        finally
        {
            using MySqlCommand enableForeignKeys = new("SET FOREIGN_KEY_CHECKS = 1;", destination);
            enableForeignKeys.ExecuteNonQuery();
        }

        int total = migratedCounts.Values.Sum();
        return new MigrationResult(total, migratedCounts);
    }

    private static int MigrateTable(
        SqliteConnection source,
        MySqlConnection destination,
        MySqlTransaction transaction,
        string table,
        CancellationToken cancellationToken)
    {
        if (!SqliteTableExists(source, table))
        {
            return 0;
        }

        List<string> sourceColumns = GetSqliteColumns(source, table);
        Dictionary<string, bool> destinationColumns = GetMySqlColumns(destination, transaction, table);
        List<string> columns = sourceColumns
            .Where(column => destinationColumns.ContainsKey(column))
            .ToList();

        if (columns.Count == 0)
        {
            return 0;
        }

        string quotedTable = QuoteIdentifier(table);
        string selectSql = $"SELECT {string.Join(", ", columns.Select(QuoteIdentifier))} FROM {quotedTable};";
        using SqliteCommand readCommand = new(selectSql, source);
        using SqliteDataReader reader = readCommand.ExecuteReader();

        List<string> parameterNames = columns.Select((_, index) => $"@p{index}").ToList();
        List<string> updateColumns = columns
            .Where(column => !destinationColumns[column])
            .ToList();

        string insertSql =
            $"INSERT INTO {quotedTable} ({string.Join(", ", columns.Select(QuoteIdentifier))}) " +
            $"VALUES ({string.Join(", ", parameterNames)})";

        if (updateColumns.Count > 0)
        {
            insertSql += " ON DUPLICATE KEY UPDATE " + string.Join(", ", updateColumns.Select(column =>
                $"{QuoteIdentifier(column)} = VALUES({QuoteIdentifier(column)})"));
        }
        else
        {
            insertSql = insertSql.Replace("INSERT INTO", "INSERT IGNORE INTO", StringComparison.Ordinal);
        }

        insertSql += ";";
        int count = 0;
        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
            using MySqlCommand insertCommand = new(insertSql, destination, transaction);
            for (int index = 0; index < columns.Count; index++)
            {
                object value = reader.IsDBNull(index) ? DBNull.Value : reader.GetValue(index);
                insertCommand.Parameters.AddWithValue(parameterNames[index], value);
            }

            insertCommand.ExecuteNonQuery();
            count++;
        }

        return count;
    }

    private static bool SqliteTableExists(SqliteConnection connection, string table)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $name;";
        command.Parameters.AddWithValue("$name", table);
        return Convert.ToInt32(command.ExecuteScalar() ?? 0) > 0;
    }

    private static List<string> GetSqliteColumns(SqliteConnection connection, string table)
    {
        List<string> columns = [];
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_info({QuoteIdentifier(table)});";
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            columns.Add(reader.GetString(1));
        }

        return columns;
    }

    private static Dictionary<string, bool> GetMySqlColumns(
        MySqlConnection connection,
        MySqlTransaction transaction,
        string table)
    {
        Dictionary<string, bool> columns = new(StringComparer.OrdinalIgnoreCase);
        using MySqlCommand command = new($"SHOW COLUMNS FROM {QuoteIdentifier(table)};", connection, transaction);
        using MySqlDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            string name = reader.GetString(reader.GetOrdinal("Field"));
            bool isPrimary = reader.GetString(reader.GetOrdinal("Key")).Equals("PRI", StringComparison.OrdinalIgnoreCase);
            columns[name] = isPrimary;
        }

        return columns;
    }

    private static string QuoteIdentifier(string identifier)
    {
        if (identifier.Any(character => !(char.IsLetterOrDigit(character) || character == '_')))
        {
            throw new InvalidOperationException($"Unsafe database identifier: {identifier}");
        }

        return $"`{identifier}`";
    }
}

public sealed record MigrationResult(
    int TotalRows,
    IReadOnlyDictionary<string, int> TableCounts)
{
    public string Summary =>
        $"Migration completed. {TotalRows} local rows were copied or updated in MySQL.";
}
