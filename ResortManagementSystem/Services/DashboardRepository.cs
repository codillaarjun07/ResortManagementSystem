using Microsoft.Data.Sqlite;

namespace ResortManagementSystem.Services;

public class DashboardRepository
{
    private readonly string _connectionString;

    public DashboardRepository()
    {
        DatabaseService databaseService = new();
        _connectionString = databaseService.ConnectionString;
    }

    public int GetRoomCountByStatus(string status)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        if (!TableExists(connection, "Rooms"))
        {
            return 0;
        }

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Rooms WHERE Status = $status;";
        command.Parameters.AddWithValue("$status", status);

        return Convert.ToInt32(command.ExecuteScalar() ?? 0);
    }

    public int GetPendingReservationsCount()
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        if (TableExists(connection, "Reservations"))
        {
            using SqliteCommand reservationsCommand = connection.CreateCommand();
            reservationsCommand.CommandText = "SELECT COUNT(*) FROM Reservations WHERE Status = 'Reserved';";

            return Convert.ToInt32(reservationsCommand.ExecuteScalar() ?? 0);
        }

        if (!TableExists(connection, "Bookings"))
        {
            return 0;
        }

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Bookings WHERE Status = 'Pending';";

        return Convert.ToInt32(command.ExecuteScalar() ?? 0);
    }

    public int GetTodayCheckInsCount()
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        if (TableExists(connection, "Reservations"))
        {
            using SqliteCommand reservationsCommand = connection.CreateCommand();
            reservationsCommand.CommandText = "SELECT COUNT(*) FROM Reservations WHERE date(CheckInDate) = date('now', 'localtime');";

            return Convert.ToInt32(reservationsCommand.ExecuteScalar() ?? 0);
        }

        if (!TableExists(connection, "Bookings"))
        {
            return 0;
        }

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Bookings WHERE date(CheckInDate) = date('now', 'localtime');";

        return Convert.ToInt32(command.ExecuteScalar() ?? 0);
    }

    public decimal GetTotalRevenue()
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        decimal reservationRevenue = 0;
        decimal foodRevenue = 0;

        if (TableExists(connection, "Payments"))
        {
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT IFNULL(SUM(Amount), 0) FROM Payments;";
            reservationRevenue = Convert.ToDecimal(command.ExecuteScalar() ?? 0);
        }

        if (TableExists(connection, "FoodPayments"))
        {
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT IFNULL(SUM(Amount), 0) FROM FoodPayments;";
            foodRevenue = Convert.ToDecimal(command.ExecuteScalar() ?? 0);
        }

        return reservationRevenue + foodRevenue;
    }

    private static bool TableExists(SqliteConnection connection, string tableName)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $tableName;";
        command.Parameters.AddWithValue("$tableName", tableName);

        return Convert.ToInt32(command.ExecuteScalar() ?? 0) > 0;
    }

}
