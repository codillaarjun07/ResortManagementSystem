namespace ResortManagementSystem.Models;

public sealed class ConnectionSettings
{
    public string Mode { get; set; } = "Local";
    public MySqlConnectionOptions MySql { get; set; } = new();

    public bool UsesMySql => Mode.Equals("Online", StringComparison.OrdinalIgnoreCase);
}

public sealed class MySqlConnectionOptions
{
    public string Host { get; set; } = string.Empty;
    public uint Port { get; set; } = 3306;
    public string Database { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string EncryptedPassword { get; set; } = string.Empty;
    public bool UseSsl { get; set; }
}
