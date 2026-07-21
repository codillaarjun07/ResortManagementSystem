using Microsoft.Data.Sqlite;
using ResortManagementSystem.Models;

namespace ResortManagementSystem.Services;

public class PaymentRepository
{
    private readonly string _connectionString;

    public PaymentRepository()
    {
        DatabaseService databaseService = new();
        _connectionString = databaseService.ConnectionString;
    }

    public List<Payment> GetAllPayments()
    {
        List<Payment> payments = [];

        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                p.Id,
                p.ReservationId,
                trim(g.FirstName || ' ' || g.LastName) AS GuestName,
                g.FullName,
                r.RoomNumber,
                p.Amount,
                p.PaymentDate,
                p.PaymentMethod,
                p.ReferenceNumber,
                p.Notes
            FROM Payments p
            INNER JOIN Reservations res ON res.Id = p.ReservationId
            INNER JOIN Guests g ON g.Id = res.GuestId
            INNER JOIN Rooms r ON r.Id = res.RoomId
            ORDER BY p.PaymentDate DESC, p.Id DESC;
            """;

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            string guestName = reader.GetString(2);
            string fullName = reader.GetString(3);

            payments.Add(new Payment
            {
                Id = reader.GetInt32(0),
                ReservationId = reader.GetInt32(1),
                GuestName = string.IsNullOrWhiteSpace(guestName) ? fullName : guestName,
                RoomNumber = reader.GetString(4),
                Amount = reader.GetDecimal(5),
                PaymentDate = DateTime.Parse(reader.GetString(6)),
                PaymentMethod = reader.GetString(7),
                ReferenceNumber = reader.GetString(8),
                Notes = reader.GetString(9)
            });
        }

        return payments;
    }

    public void AddPayment(Payment payment)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO Payments (
                ReservationId,
                Amount,
                PaymentDate,
                PaymentMethod,
                ReferenceNumber,
                Notes)
            VALUES (
                $reservationId,
                $amount,
                $paymentDate,
                $paymentMethod,
                $referenceNumber,
                $notes);
            """;
        AddPaymentParameters(command, payment);
        command.ExecuteNonQuery();
    }

    public void UpdatePayment(Payment payment)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE Payments
            SET ReservationId = $reservationId,
                Amount = $amount,
                PaymentDate = $paymentDate,
                PaymentMethod = $paymentMethod,
                ReferenceNumber = $referenceNumber,
                Notes = $notes
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$id", payment.Id);
        AddPaymentParameters(command, payment);
        command.ExecuteNonQuery();
    }

    public void DeletePayment(int id)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Payments WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public List<ReservationPaymentOption> GetReservationsForDropdown()
    {
        List<ReservationPaymentOption> reservations = [];

        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                res.Id,
                trim(g.FirstName || ' ' || g.LastName) AS GuestName,
                g.FullName,
                r.RoomNumber,
                res.TotalAmount
            FROM Reservations res
            INNER JOIN Guests g ON g.Id = res.GuestId
            INNER JOIN Rooms r ON r.Id = res.RoomId
            ORDER BY res.CheckInDate DESC, res.Id DESC;
            """;

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            string guestName = reader.GetString(1);
            string fullName = reader.GetString(2);

            reservations.Add(new ReservationPaymentOption
            {
                ReservationId = reader.GetInt32(0),
                GuestName = string.IsNullOrWhiteSpace(guestName) ? fullName : guestName,
                RoomNumber = reader.GetString(3),
                TotalAmount = reader.GetDecimal(4)
            });
        }

        return reservations;
    }

    private static void AddPaymentParameters(SqliteCommand command, Payment payment)
    {
        command.Parameters.AddWithValue("$reservationId", payment.ReservationId);
        command.Parameters.AddWithValue("$amount", payment.Amount);
        command.Parameters.AddWithValue("$paymentDate", payment.PaymentDate.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$paymentMethod", payment.PaymentMethod);
        command.Parameters.AddWithValue("$referenceNumber", payment.ReferenceNumber.Trim());
        command.Parameters.AddWithValue("$notes", payment.Notes.Trim());
    }
}
