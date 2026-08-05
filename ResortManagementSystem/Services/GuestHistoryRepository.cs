using Microsoft.Data.Sqlite;
using ResortManagementSystem.Models;

namespace ResortManagementSystem.Services;

public sealed class GuestHistoryRepository
{
    private readonly string _connectionString;

    public GuestHistoryRepository()
    {
        DatabaseService databaseService = new();
        _connectionString = databaseService.LocalConnectionString;
    }

    public List<GuestHistoryItem> GetGuestHistory(int guestId)
    {
        List<GuestHistoryItem> history = [];

        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        LoadReservations(connection, guestId, history);
        LoadPayments(connection, guestId, history);
        LoadFoodOrders(connection, guestId, history);
        if (TableExists(connection, "RentalBookings") && TableExists(connection, "RentalAssets"))
        {
            LoadRentalBookings(connection, guestId, history);
        }

        return history
            .OrderByDescending(item => item.Timestamp)
            .ThenByDescending(item => item.TransactionNumber)
            .ToList();
    }

    private static void LoadReservations(
        SqliteConnection connection,
        int guestId,
        ICollection<GuestHistoryItem> history)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                r.Id,
                r.CheckInDate,
                IFNULL(r.CheckInTime, '14:00'),
                IFNULL(r.TotalAmount, 0),
                IFNULL(r.Status, 'Reserved'),
                IFNULL(r.Notes, ''),
                IFNULL(room.RoomNumber, ''),
                IFNULL(room.RoomType, '')
            FROM Reservations r
            LEFT JOIN Rooms room ON room.Id = r.RoomId
            WHERE r.GuestId = $guestId;
            """;
        command.Parameters.AddWithValue("$guestId", guestId);

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            string roomNumber = reader.GetString(6);
            string roomType = reader.GetString(7);
            string service = string.IsNullOrWhiteSpace(roomNumber)
                ? "Room reservation"
                : $"Room {roomNumber}{(string.IsNullOrWhiteSpace(roomType) ? string.Empty : $" - {roomType}")}";

            history.Add(new GuestHistoryItem
            {
                TransactionNumber = $"RES-{reader.GetInt32(0):D5}",
                Timestamp = ParseTimestamp(reader.GetString(1), reader.GetString(2)),
                Type = "Room Reservation",
                Service = service,
                Amount = Convert.ToDecimal(reader.GetDouble(3)),
                Status = reader.GetString(4),
                Notes = reader.GetString(5)
            });
        }
    }

    private static void LoadPayments(
        SqliteConnection connection,
        int guestId,
        ICollection<GuestHistoryItem> history)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                p.Id,
                p.PaymentDate,
                IFNULL(p.Amount, 0),
                IFNULL(p.PaymentMethod, ''),
                IFNULL(p.ReferenceNumber, ''),
                IFNULL(p.Notes, ''),
                r.Id
            FROM Payments p
            INNER JOIN Reservations r ON r.Id = p.ReservationId
            WHERE r.GuestId = $guestId;
            """;
        command.Parameters.AddWithValue("$guestId", guestId);

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            string method = reader.GetString(3);
            string reference = reader.GetString(4);
            string notes = reader.GetString(5);
            string detail = string.Join(
                " | ",
                new[] { method, reference, notes }.Where(value => !string.IsNullOrWhiteSpace(value)));

            history.Add(new GuestHistoryItem
            {
                TransactionNumber = $"PAY-{reader.GetInt32(0):D5}",
                Timestamp = ParseTimestamp(reader.GetString(1), string.Empty),
                Type = "Payment",
                Service = $"Reservation RES-{reader.GetInt32(6):D5}",
                Amount = Convert.ToDecimal(reader.GetDouble(2)),
                Status = "Recorded",
                Notes = detail
            });
        }
    }

    private static void LoadFoodOrders(
        SqliteConnection connection,
        int guestId,
        ICollection<GuestHistoryItem> history)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                Id,
                OrderDate,
                IFNULL(TotalAmount, 0),
                IFNULL(Status, 'Pending'),
                IFNULL(PaymentStatus, 'Unpaid'),
                IFNULL(Notes, '')
            FROM FoodOrders
            WHERE GuestId = $guestId;
            """;
        command.Parameters.AddWithValue("$guestId", guestId);

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            string orderStatus = reader.GetString(3);
            string paymentStatus = reader.GetString(4);

            history.Add(new GuestHistoryItem
            {
                TransactionNumber = $"FOOD-{reader.GetInt32(0):D5}",
                Timestamp = ParseTimestamp(reader.GetString(1), string.Empty),
                Type = "Food Order",
                Service = "Food packages / catering",
                Amount = Convert.ToDecimal(reader.GetDouble(2)),
                Status = $"{orderStatus} / {paymentStatus}",
                Notes = reader.GetString(5)
            });
        }
    }


    private static void LoadRentalBookings(
        SqliteConnection connection,
        int guestId,
        ICollection<GuestHistoryItem> history)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                b.Id,
                b.StartAt,
                IFNULL(b.TotalAmount, 0),
                IFNULL(b.Status, 'Reserved'),
                IFNULL(b.Notes, ''),
                IFNULL(a.Name, ''),
                IFNULL(a.AssetType, 'Rental Amenity')
            FROM RentalBookings b
            LEFT JOIN RentalAssets a ON a.Id = b.RentalAssetId
            WHERE b.GuestId = $guestId;
            """;
        command.Parameters.AddWithValue("$guestId", guestId);

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            string assetName = reader.GetString(5);
            string assetType = reader.GetString(6);
            string service = string.IsNullOrWhiteSpace(assetName)
                ? assetType
                : $"{assetName} ({assetType})";

            history.Add(new GuestHistoryItem
            {
                TransactionNumber = $"RENT-{reader.GetInt32(0):D5}",
                Timestamp = ParseTimestamp(reader.GetString(1), string.Empty),
                Type = "Amenity Rental",
                Service = service,
                Amount = Convert.ToDecimal(reader.GetDouble(2)),
                Status = reader.GetString(3),
                Notes = reader.GetString(4)
            });
        }
    }

    private static bool TableExists(SqliteConnection connection, string tableName)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $tableName;";
        command.Parameters.AddWithValue("$tableName", tableName);
        return Convert.ToInt64(command.ExecuteScalar() ?? 0L) > 0;
    }

    private static DateTime ParseTimestamp(string dateValue, string timeValue)
    {
        string combined = string.IsNullOrWhiteSpace(timeValue)
            ? dateValue
            : $"{dateValue} {timeValue}";

        return DateTime.TryParse(combined, out DateTime parsed)
            ? parsed
            : DateTime.MinValue;
    }
}
