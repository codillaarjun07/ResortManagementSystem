using ResortManagementSystem.DataAccess;
using ResortManagementSystem.Models;

namespace ResortManagementSystem.Services;

public sealed class RentalBookingRepository
{
    private readonly string _connectionString;

    public RentalBookingRepository()
    {
        DatabaseService databaseService = new();
        _connectionString = databaseService.ConnectionString;
    }

    public List<RentalBookingSummary> GetAllBookings()
    {
        List<RentalBookingSummary> bookings = [];
        using AppDbConnection connection = new(_connectionString);
        connection.Open();

        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT b.Id, b.RentalAssetId, b.GuestId, b.StartAt, b.EndAt,
                   b.Units, b.TotalAmount, b.Status, b.Notes,
                   a.Name, a.AssetType, a.RateType,
                   trim(COALESCE(g.FirstName, '') || ' ' || COALESCE(g.LastName, '')),
                   COALESCE(g.PhoneNumber, ''), COALESCE(g.Email, '')
            FROM RentalBookings b
            INNER JOIN RentalAssets a ON a.Id = b.RentalAssetId
            INNER JOIN Guests g ON g.Id = b.GuestId
            ORDER BY
                CASE b.Status
                    WHEN 'Occupied' THEN 0
                    WHEN 'Reserved' THEN 1
                    WHEN 'Completed' THEN 2
                    ELSE 3
                END,
                b.StartAt DESC,
                b.Id DESC;
            """;

        using AppDbDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            bookings.Add(new RentalBookingSummary
            {
                Id = reader.GetInt32(0),
                RentalAssetId = reader.GetInt32(1),
                GuestId = reader.GetInt32(2),
                StartAt = DateTime.Parse(reader.GetString(3)),
                EndAt = DateTime.Parse(reader.GetString(4)),
                Units = reader.GetInt32(5),
                TotalAmount = reader.GetDecimal(6),
                Status = reader.GetString(7),
                Notes = reader.GetString(8),
                AssetName = reader.GetString(9),
                AssetType = reader.GetString(10),
                RateType = reader.GetString(11),
                GuestName = reader.GetString(12).Trim(),
                GuestPhoneNumber = reader.GetString(13),
                GuestEmail = reader.GetString(14)
            });
        }

        return bookings;
    }

    public void UpdateStatus(int bookingId, string expectedStatus, string newStatus)
    {
        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE RentalBookings
            SET Status = $newStatus,
                UpdatedAt = $updatedAt
            WHERE Id = $id
              AND Status = $expectedStatus;
            """;
        command.Parameters.AddWithValue("$newStatus", newStatus);
        command.Parameters.AddWithValue("$updatedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        command.Parameters.AddWithValue("$id", bookingId);
        command.Parameters.AddWithValue("$expectedStatus", expectedStatus);
        if (command.ExecuteNonQuery() == 0)
        {
            throw new InvalidOperationException("The rental booking changed before this action completed. Refresh and try again.");
        }
    }
}
