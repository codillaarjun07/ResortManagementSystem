using Microsoft.Data.Sqlite;
using ResortManagementSystem.Models;

namespace ResortManagementSystem.Services;

public class ReservationRepository
{
    private readonly string _connectionString;

    public ReservationRepository()
    {
        DatabaseService databaseService = new();
        _connectionString = databaseService.ConnectionString;
    }

    public List<Reservation> GetAllReservations()
    {
        List<Reservation> reservations = [];
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                res.Id,
                res.GuestId,
                res.RoomId,
                trim(COALESCE(NULLIF(g.FirstName, ''), '') || ' ' || COALESCE(NULLIF(g.LastName, ''), '')) AS GuestName,
                r.RoomNumber,
                r.RoomType,
                r.PricePerNight,
                res.CheckInDate,
                res.CheckOutDate,
                IFNULL(res.CheckInTime, '14:00'),
                IFNULL(res.CheckOutTime, '12:00'),
                res.Nights,
                res.TotalAmount,
                res.Status,
                res.Notes,
                COALESCE(NULLIF(g.PhoneNumber, ''), NULLIF(g.ContactNumber, ''), ''),
                IFNULL(g.Email, ''),
                IFNULL(g.Address, ''),
                IFNULL(g.IdType, ''),
                IFNULL(g.IdNumber, ''),
                IFNULL(g.Notes, ''),
                IFNULL((SELECT SUM(p.Amount) FROM Payments p WHERE p.ReservationId = res.Id), 0),
                IFNULL(g.FullName, '')
            FROM Reservations res
            INNER JOIN Guests g ON g.Id = res.GuestId
            INNER JOIN Rooms r ON r.Id = res.RoomId
            ORDER BY date(res.CheckInDate) DESC, res.Id DESC;
            """;

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            string guestName = reader.GetString(3).Trim();
            string legacyFullName = reader.GetString(22).Trim();
            reservations.Add(new Reservation
            {
                Id = reader.GetInt32(0),
                GuestId = reader.GetInt32(1),
                RoomId = reader.GetInt32(2),
                GuestName = string.IsNullOrWhiteSpace(guestName) ? legacyFullName : guestName,
                RoomNumber = reader.GetString(4),
                RoomType = reader.GetString(5),
                PricePerNight = reader.GetDecimal(6),
                CheckInDate = DateTime.Parse(reader.GetString(7)),
                CheckOutDate = DateTime.Parse(reader.GetString(8)),
                CheckInTime = reader.GetString(9),
                CheckOutTime = reader.GetString(10),
                Nights = reader.GetInt32(11),
                TotalAmount = reader.GetDecimal(12),
                Status = reader.GetString(13),
                Notes = reader.GetString(14),
                GuestPhoneNumber = reader.GetString(15),
                GuestEmail = reader.GetString(16),
                GuestAddress = reader.GetString(17),
                GuestIdType = reader.GetString(18),
                GuestIdNumber = reader.GetString(19),
                GuestNotes = reader.GetString(20),
                AmountPaid = reader.GetDecimal(21)
            });
        }

        return reservations;
    }

    public List<Payment> GetPaymentsForReservation(int reservationId)
    {
        List<Payment> payments = [];
        using SqliteConnection connection = new(_connectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT Id, ReservationId, Amount, PaymentDate, PaymentMethod, ReferenceNumber, Notes
            FROM Payments
            WHERE ReservationId = $reservationId
            ORDER BY date(PaymentDate) DESC, Id DESC;
            """;
        command.Parameters.AddWithValue("$reservationId", reservationId);

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            payments.Add(new Payment
            {
                Id = reader.GetInt32(0),
                ReservationId = reader.GetInt32(1),
                Amount = reader.GetDecimal(2),
                PaymentDate = DateTime.Parse(reader.GetString(3)),
                PaymentMethod = reader.GetString(4),
                ReferenceNumber = reader.GetString(5),
                Notes = reader.GetString(6)
            });
        }

        return payments;
    }

    public bool HasOverlappingReservation(int roomId, DateTime checkInDate, DateTime checkOutDate, int ignoredReservationId = 0)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT COUNT(*)
            FROM Reservations
            WHERE RoomId = $roomId
              AND Id <> $ignoredReservationId
              AND Status IN ('Reserved', 'Checked In')
              AND date(CheckInDate) < date($checkOutDate)
              AND date(CheckOutDate) > date($checkInDate);
            """;
        command.Parameters.AddWithValue("$roomId", roomId);
        command.Parameters.AddWithValue("$ignoredReservationId", ignoredReservationId);
        command.Parameters.AddWithValue("$checkInDate", ToDateText(checkInDate));
        command.Parameters.AddWithValue("$checkOutDate", ToDateText(checkOutDate));
        return (long)(command.ExecuteScalar() ?? 0L) > 0;
    }

    public void AddReservation(Reservation reservation)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();
        using SqliteTransaction transaction = connection.BeginTransaction();
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            INSERT INTO Reservations (
                GuestId, RoomId, CheckInDate, CheckOutDate, CheckInTime, CheckOutTime,
                Nights, TotalAmount, Status, Notes)
            VALUES (
                $guestId, $roomId, $checkInDate, $checkOutDate, $checkInTime, $checkOutTime,
                $nights, $totalAmount, $status, $notes);
            """;
        AddReservationParameters(command, reservation);
        command.ExecuteNonQuery();
        UpdateRoomStatus(connection, transaction, reservation.RoomId, reservation.Status);
        transaction.Commit();
    }

    public void UpdateReservation(Reservation reservation)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();
        int oldRoomId = GetReservationRoomId(connection, reservation.Id);
        using SqliteTransaction transaction = connection.BeginTransaction();
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            UPDATE Reservations
            SET GuestId = $guestId,
                RoomId = $roomId,
                CheckInDate = $checkInDate,
                CheckOutDate = $checkOutDate,
                CheckInTime = $checkInTime,
                CheckOutTime = $checkOutTime,
                Nights = $nights,
                TotalAmount = $totalAmount,
                Status = $status,
                Notes = $notes
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$id", reservation.Id);
        AddReservationParameters(command, reservation);
        command.ExecuteNonQuery();

        if (oldRoomId > 0 && oldRoomId != reservation.RoomId)
        {
            SetRoomAvailableIfNoActiveReservations(connection, transaction, oldRoomId);
        }

        UpdateRoomStatus(connection, transaction, reservation.RoomId, reservation.Status);
        transaction.Commit();
    }

    public void UpdateReservationStatus(int reservationId, string status)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();
        int roomId = GetReservationRoomId(connection, reservationId);
        using SqliteTransaction transaction = connection.BeginTransaction();
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "UPDATE Reservations SET Status = $status WHERE Id = $id;";
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$id", reservationId);
        command.ExecuteNonQuery();
        if (roomId > 0)
        {
            UpdateRoomStatus(connection, transaction, roomId, status);
        }
        transaction.Commit();
    }

    public void DeleteReservation(int id)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();
        int roomId = GetReservationRoomId(connection, id);
        using SqliteTransaction transaction = connection.BeginTransaction();
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "DELETE FROM Reservations WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
        if (roomId > 0)
        {
            SetRoomAvailableIfNoActiveReservations(connection, transaction, roomId);
        }
        transaction.Commit();
    }

    private static void AddReservationParameters(SqliteCommand command, Reservation reservation)
    {
        command.Parameters.AddWithValue("$guestId", reservation.GuestId);
        command.Parameters.AddWithValue("$roomId", reservation.RoomId);
        command.Parameters.AddWithValue("$checkInDate", ToDateText(reservation.CheckInDate));
        command.Parameters.AddWithValue("$checkOutDate", ToDateText(reservation.CheckOutDate));
        command.Parameters.AddWithValue("$checkInTime", NormalizeTime(reservation.CheckInTime, "14:00"));
        command.Parameters.AddWithValue("$checkOutTime", NormalizeTime(reservation.CheckOutTime, "12:00"));
        command.Parameters.AddWithValue("$nights", reservation.Nights);
        command.Parameters.AddWithValue("$totalAmount", reservation.TotalAmount);
        command.Parameters.AddWithValue("$status", reservation.Status);
        command.Parameters.AddWithValue("$notes", reservation.Notes.Trim());
    }

    private static int GetReservationRoomId(SqliteConnection connection, int reservationId)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT RoomId FROM Reservations WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", reservationId);
        object? result = command.ExecuteScalar();
        return result is null ? 0 : Convert.ToInt32(result);
    }

    private static void UpdateRoomStatus(SqliteConnection connection, SqliteTransaction transaction, int roomId, string reservationStatus)
    {
        if (reservationStatus == "Checked In")
        {
            SetRoomStatus(connection, transaction, roomId, "Occupied");
            return;
        }

        if (reservationStatus is "Checked Out" or "Cancelled" or "Reserved")
        {
            SetRoomAvailableIfNoActiveReservations(connection, transaction, roomId);
        }
    }

    private static void SetRoomAvailableIfNoActiveReservations(SqliteConnection connection, SqliteTransaction transaction, int roomId)
    {
        using SqliteCommand countCommand = connection.CreateCommand();
        countCommand.Transaction = transaction;
        countCommand.CommandText =
            """
            SELECT COUNT(*)
            FROM Reservations
            WHERE RoomId = $roomId
              AND Status = 'Checked In';
            """;
        countCommand.Parameters.AddWithValue("$roomId", roomId);
        long activeCount = (long)(countCommand.ExecuteScalar() ?? 0L);
        if (activeCount == 0)
        {
            SetRoomStatus(connection, transaction, roomId, "Available");
        }
    }

    private static void SetRoomStatus(SqliteConnection connection, SqliteTransaction transaction, int roomId, string status)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            UPDATE Rooms
            SET Status = $status
            WHERE Id = $roomId
              AND Status NOT IN ('Maintenance', 'Cleaning');
            """;
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$roomId", roomId);
        command.ExecuteNonQuery();
    }

    private static string NormalizeTime(string value, string fallback)
    {
        return TimeOnly.TryParse(value, out TimeOnly time) ? time.ToString("HH:mm") : fallback;
    }

    private static string ToDateText(DateTime date) => date.ToString("yyyy-MM-dd");
}
