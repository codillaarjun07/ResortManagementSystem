using ResortManagementSystem.DataAccess;
using ResortManagementSystem.Models;

namespace ResortManagementSystem.Services;

public sealed class NotificationRepository
{
    private readonly string _connectionString;

    public NotificationRepository()
    {
        _connectionString = new DatabaseService().ConnectionString;
    }

    public List<AppNotification> GetRecent(int limit = 20)
    {
        List<AppNotification> notifications = [];
        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT Id, Type, Title, Message, EntityType, EntityId, IsRead, CreatedAt
            FROM Notifications
            ORDER BY IsRead, CreatedAt DESC, Id DESC
            LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$limit", Math.Clamp(limit, 1, 100));

        using AppDbDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            notifications.Add(new AppNotification
            {
                Id = reader.GetInt32(0),
                Type = reader.GetString(1),
                Title = reader.GetString(2),
                Message = reader.GetString(3),
                EntityType = reader.GetString(4),
                EntityId = reader.GetInt32(5),
                IsRead = reader.GetInt32(6) == 1,
                CreatedAtUtc = ParseUtc(reader.GetString(7))
            });
        }

        return notifications;
    }

    public int GetUnreadCount()
    {
        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Notifications WHERE IsRead = 0;";
        return Convert.ToInt32(command.ExecuteScalar() ?? 0);
    }

    public void MarkRead(int id)
    {
        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText = "UPDATE Notifications SET IsRead = 1, ReadAt = $readAt WHERE Id = $id;";
        command.Parameters.AddWithValue("$readAt", UtcText(DateTime.UtcNow));
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public void MarkAllRead()
    {
        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText = "UPDATE Notifications SET IsRead = 1, ReadAt = $readAt WHERE IsRead = 0;";
        command.Parameters.AddWithValue("$readAt", UtcText(DateTime.UtcNow));
        command.ExecuteNonQuery();
    }

    private static DateTime ParseUtc(string value)
    {
        return DateTime.TryParse(value, out DateTime parsed)
            ? DateTime.SpecifyKind(parsed, DateTimeKind.Utc)
            : DateTime.UtcNow;
    }

    private static string UtcText(DateTime value) => value.ToString("yyyy-MM-dd HH:mm:ss");
}
