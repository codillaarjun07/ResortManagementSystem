using System.Data.Common;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using ResortManagementSystem.Services;

namespace ResortManagementSystem.DataAccess;

public enum DatabaseProviderKind
{
    SQLite,
    MySql
}

public sealed class AppDbConnection : IDisposable
{
    private readonly DbConnection _inner;

    public AppDbConnection(string connectionString)
    {
        Provider = DatabaseService.ActiveProvider;
        _inner = Provider == DatabaseProviderKind.MySql
            ? new MySqlConnection(connectionString)
            : new SqliteConnection(connectionString);
    }

    public DatabaseProviderKind Provider { get; }
    internal DbConnection Inner => _inner;

    public void Open() => _inner.Open();
    public Task OpenAsync(CancellationToken cancellationToken = default) => _inner.OpenAsync(cancellationToken);
    public void Close() => _inner.Close();
    public AppDbCommand CreateCommand() => new(_inner.CreateCommand(), Provider);
    public AppDbTransaction BeginTransaction() => new(_inner.BeginTransaction());
    public void Dispose() => _inner.Dispose();
}

public sealed class AppDbTransaction : IDisposable
{
    internal AppDbTransaction(DbTransaction inner)
    {
        Inner = inner;
    }

    internal DbTransaction Inner { get; }

    public void Commit() => Inner.Commit();
    public void Rollback() => Inner.Rollback();
    public void Dispose() => Inner.Dispose();
}

public sealed class AppDbCommand : IDisposable
{
    private readonly DbCommand _inner;
    private readonly DatabaseProviderKind _provider;
    private AppDbTransaction? _transaction;

    internal AppDbCommand(DbCommand inner, DatabaseProviderKind provider)
    {
        _inner = inner;
        _provider = provider;
        Parameters = new AppDbParameterCollection(_inner, provider);
    }

    public string CommandText
    {
        get => _inner.CommandText;
        set => _inner.CommandText = SqlDialect.Normalize(value, _provider);
    }

    public int CommandTimeout
    {
        get => _inner.CommandTimeout;
        set => _inner.CommandTimeout = value;
    }

    public AppDbTransaction? Transaction
    {
        get => _transaction;
        set
        {
            _transaction = value;
            _inner.Transaction = value?.Inner;
        }
    }

    public AppDbParameterCollection Parameters { get; }

    public int ExecuteNonQuery() => _inner.ExecuteNonQuery();
    public Task<int> ExecuteNonQueryAsync(CancellationToken cancellationToken = default) =>
        _inner.ExecuteNonQueryAsync(cancellationToken);

    public object? ExecuteScalar()
    {
        object? value = _inner.ExecuteScalar();
        return value is ulong unsigned && unsigned <= long.MaxValue ? (long)unsigned : value;
    }

    public async Task<object?> ExecuteScalarAsync(CancellationToken cancellationToken = default)
    {
        object? value = await _inner.ExecuteScalarAsync(cancellationToken);
        return value is ulong unsigned && unsigned <= long.MaxValue ? (long)unsigned : value;
    }

    public AppDbDataReader ExecuteReader() => new(_inner.ExecuteReader());
    public async Task<AppDbDataReader> ExecuteReaderAsync(CancellationToken cancellationToken = default) =>
        new(await _inner.ExecuteReaderAsync(cancellationToken));

    public void Dispose() => _inner.Dispose();
}

public sealed class AppDbParameterCollection
{
    private readonly DbCommand _command;
    private readonly DatabaseProviderKind _provider;

    internal AppDbParameterCollection(DbCommand command, DatabaseProviderKind provider)
    {
        _command = command;
        _provider = provider;
    }

    public DbParameter AddWithValue(string parameterName, object? value)
    {
        DbParameter parameter = _command.CreateParameter();
        parameter.ParameterName = SqlDialect.NormalizeParameterName(parameterName, _provider);
        parameter.Value = value ?? DBNull.Value;
        _command.Parameters.Add(parameter);
        return parameter;
    }

    public void Clear() => _command.Parameters.Clear();
}

public sealed class AppDbDataReader : IDisposable
{
    private readonly DbDataReader _inner;

    internal AppDbDataReader(DbDataReader inner)
    {
        _inner = inner;
    }

    public int FieldCount => _inner.FieldCount;
    public object this[int ordinal] => _inner[ordinal];
    public object this[string name] => _inner[name];

    public bool Read() => _inner.Read();
    public Task<bool> ReadAsync(CancellationToken cancellationToken = default) => _inner.ReadAsync(cancellationToken);
    public bool IsDBNull(int ordinal) => _inner.IsDBNull(ordinal);
    public string GetName(int ordinal) => _inner.GetName(ordinal);
    public int GetOrdinal(string name) => _inner.GetOrdinal(name);
    public object GetValue(int ordinal) => _inner.GetValue(ordinal);
    public bool HasRows => _inner.HasRows;
    public int RecordsAffected => _inner.RecordsAffected;
    public byte GetByte(int ordinal) => Convert.ToByte(_inner.GetValue(ordinal), CultureInfo.InvariantCulture);
    public short GetInt16(int ordinal) => Convert.ToInt16(_inner.GetValue(ordinal), CultureInfo.InvariantCulture);
    public int GetInt32(int ordinal) => Convert.ToInt32(_inner.GetValue(ordinal), CultureInfo.InvariantCulture);
    public long GetInt64(int ordinal) => Convert.ToInt64(_inner.GetValue(ordinal), CultureInfo.InvariantCulture);
    public float GetFloat(int ordinal) => Convert.ToSingle(_inner.GetValue(ordinal), CultureInfo.InvariantCulture);
    public decimal GetDecimal(int ordinal) => Convert.ToDecimal(_inner.GetValue(ordinal), CultureInfo.InvariantCulture);
    public double GetDouble(int ordinal) => Convert.ToDouble(_inner.GetValue(ordinal), CultureInfo.InvariantCulture);
    public bool GetBoolean(int ordinal) => Convert.ToBoolean(_inner.GetValue(ordinal), CultureInfo.InvariantCulture);
    public DateTime GetDateTime(int ordinal) => Convert.ToDateTime(_inner.GetValue(ordinal), CultureInfo.InvariantCulture);
    public Guid GetGuid(int ordinal)
    {
        object value = _inner.GetValue(ordinal);
        return value is Guid guid ? guid : Guid.Parse(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty);
    }

    public string GetString(int ordinal)
    {
        object value = _inner.GetValue(ordinal);
        return value switch
        {
            DBNull => string.Empty,
            string text => text,
            DateTime dateTime when dateTime.TimeOfDay == TimeSpan.Zero => dateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateTime dateTime => dateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            TimeSpan time => time.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture),
            _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty
        };
    }

    public void Close() => _inner.Close();
    public void Dispose() => _inner.Dispose();
}

internal static class SqlDialect
{
    private static readonly Regex ParameterRegex = new(@"\$(?<name>[A-Za-z_][A-Za-z0-9_]*)", RegexOptions.Compiled);
    private static readonly Regex LikeConcatRegex = new(
        @"LIKE\s+'%'\s*\|\|\s*(?<parameter>@[A-Za-z_][A-Za-z0-9_]*)\s*\|\|\s*'%'",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex ConflictRegex = new(
        @"ON\s+CONFLICT\s*\([^\)]*\)\s+DO\s+UPDATE\s+SET",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex ExcludedRegex = new(
        @"excluded\.(?<column>[A-Za-z_][A-Za-z0-9_]*)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static string NormalizeParameterName(string parameterName, DatabaseProviderKind provider)
    {
        if (provider != DatabaseProviderKind.MySql)
        {
            return parameterName;
        }

        return parameterName.StartsWith('$') ? "@" + parameterName[1..] : parameterName;
    }

    public static string Normalize(string sql, DatabaseProviderKind provider)
    {
        if (provider != DatabaseProviderKind.MySql || string.IsNullOrWhiteSpace(sql))
        {
            return sql;
        }

        string normalized = ParameterRegex.Replace(sql, "@${name}");
        normalized = normalized.Replace("last_insert_rowid()", "LAST_INSERT_ID()", StringComparison.OrdinalIgnoreCase);
        normalized = normalized.Replace("date('now', 'localtime')", "CURDATE()", StringComparison.OrdinalIgnoreCase);
        normalized = normalized.Replace("date('now')", "CURDATE()", StringComparison.OrdinalIgnoreCase);
        normalized = normalized.Replace("datetime('now', 'localtime')", "NOW()", StringComparison.OrdinalIgnoreCase);
        normalized = normalized.Replace("INSERT OR IGNORE", "INSERT IGNORE", StringComparison.OrdinalIgnoreCase);
        normalized = normalized.Replace("INSERT OR REPLACE", "REPLACE", StringComparison.OrdinalIgnoreCase);
        normalized = normalized.Replace("COLLATE NOCASE", "COLLATE utf8mb4_unicode_ci", StringComparison.OrdinalIgnoreCase);

        normalized = ConflictRegex.Replace(normalized, "ON DUPLICATE KEY UPDATE");
        normalized = ExcludedRegex.Replace(normalized, "VALUES(${column})");
        normalized = LikeConcatRegex.Replace(normalized, "LIKE CONCAT('%', ${parameter}, '%')");

        normalized = normalized.Replace(
            "trim(COALESCE(NULLIF(g.FirstName, ''), '') || ' ' || COALESCE(NULLIF(g.LastName, ''), ''))",
            "TRIM(CONCAT(COALESCE(NULLIF(g.FirstName, ''), ''), ' ', COALESCE(NULLIF(g.LastName, ''), '')))",
            StringComparison.OrdinalIgnoreCase);
        normalized = normalized.Replace(
            "trim(g.FirstName || ' ' || g.LastName)",
            "TRIM(CONCAT(g.FirstName, ' ', g.LastName))",
            StringComparison.OrdinalIgnoreCase);
        normalized = normalized.Replace(
            "group_concat(i.PackageName || ' x' || i.Quantity, ', ')",
            "GROUP_CONCAT(CONCAT(i.PackageName, ' x', i.Quantity) SEPARATOR ', ')",
            StringComparison.OrdinalIgnoreCase);
        normalized = normalized.Replace(
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = @tableName;",
            "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name = @tableName;",
            StringComparison.OrdinalIgnoreCase);

        return normalized;
    }
}
