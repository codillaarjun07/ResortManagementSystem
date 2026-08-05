using ResortManagementSystem.DataAccess;
using ResortManagementSystem.Models;

namespace ResortManagementSystem.Services;

public class RoomRepository
{
    private readonly string _connectionString;

    public RoomRepository()
    {
        DatabaseService databaseService = new();
        _connectionString = databaseService.ConnectionString;
    }

    public List<Room> GetAllRooms()
    {
        List<Room> rooms = [];

        using AppDbConnection connection = new(_connectionString);
        connection.Open();

        using (AppDbCommand command = connection.CreateCommand())
        {
            command.CommandText =
                """
                SELECT Id, RoomNumber, RoomType, PricePerNight, Capacity, Status, Description, ImagePath, Amenities, BedType, Rating
                FROM Rooms
                ORDER BY RoomNumber;
                """;

            using AppDbDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                rooms.Add(new Room
                {
                    Id = reader.GetInt32(0),
                    RoomNumber = reader.GetString(1),
                    RoomType = reader.GetString(2),
                    PricePerNight = reader.GetDecimal(3),
                    Capacity = reader.GetInt32(4),
                    Status = reader.GetString(5),
                    EffectiveStatus = reader.GetString(5),
                    Description = reader.GetString(6),
                    ImagePath = reader.GetString(7),
                    Amenities = reader.GetString(8),
                    BedType = reader.GetString(9),
                    Rating = reader.GetDecimal(10)
                });
            }
        }

        foreach (Room room in rooms)
        {
            LoadOperationalStatus(connection, room);
        }

        return rooms;
    }

    public void AddRoom(Room room)
    {
        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO Rooms (RoomNumber, RoomType, PricePerNight, Capacity, Status, Description, ImagePath, Amenities, BedType, Rating)
            VALUES ($roomNumber, $roomType, $pricePerNight, $capacity, $status, $description, $imagePath, $amenities, $bedType, $rating);
            """;
        AddRoomParameters(command, room);
        command.ExecuteNonQuery();
    }

    public void UpdateRoom(Room room)
    {
        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE Rooms
            SET RoomNumber = $roomNumber,
                RoomType = $roomType,
                PricePerNight = $pricePerNight,
                Capacity = $capacity,
                Status = $status,
                Description = $description,
                ImagePath = $imagePath,
                Amenities = $amenities,
                BedType = $bedType,
                Rating = $rating
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$id", room.Id);
        AddRoomParameters(command, room);
        command.ExecuteNonQuery();
    }

    public void DeleteRoom(int id)
    {
        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Rooms WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    private static void LoadOperationalStatus(AppDbConnection connection, Room room)
    {
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                res.Id,
                res.GuestId,
                res.Status,
                res.CheckInDate,
                IFNULL(res.CheckInTime, '14:00'),
                res.CheckOutDate,
                IFNULL(res.CheckOutTime, '12:00'),
                res.Nights,
                trim(COALESCE(NULLIF(g.FirstName, ''), '') || ' ' || COALESCE(NULLIF(g.LastName, ''), '')),
                COALESCE(NULLIF(g.PhoneNumber, ''), NULLIF(g.ContactNumber, ''), ''),
                IFNULL(g.Email, '')
            FROM Reservations res
            INNER JOIN Guests g ON g.Id = res.GuestId
            WHERE res.RoomId = $roomId
              AND res.Status IN ('Checked In', 'Reserved', 'Confirmed', 'Pending')
              AND (res.Status <> 'Pending' OR res.ExpiresAt IS NULL OR res.ExpiresAt > CURRENT_TIMESTAMP)
              AND date(res.CheckOutDate) >= date('now', 'localtime')
            ORDER BY
                CASE WHEN res.Status = 'Checked In' THEN 0 ELSE 1 END,
                date(res.CheckInDate),
                res.Id
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$roomId", room.Id);

        using AppDbDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            room.EffectiveStatus = room.Status.Equals("Occupied", StringComparison.OrdinalIgnoreCase)
                ? "Available"
                : room.Status;
            return;
        }

        room.ActiveReservationId = reader.GetInt32(0);
        room.ActiveGuestId = reader.GetInt32(1);
        room.ActiveReservationStatus = reader.GetString(2);
        room.ActiveCheckInDate = DateTime.Parse(reader.GetString(3));
        room.ActiveCheckInTime = reader.GetString(4);
        room.ActiveCheckOutDate = DateTime.Parse(reader.GetString(5));
        room.ActiveCheckOutTime = reader.GetString(6);
        room.ActiveStayNights = reader.GetInt32(7);
        room.ActiveGuestName = reader.GetString(8).Trim();
        room.ActiveGuestContact = reader.GetString(9);
        room.ActiveGuestEmail = reader.GetString(10);

        if (room.ActiveReservationStatus == "Checked In")
        {
            room.EffectiveStatus = "Occupied";
        }
        else if (room.Status is "Maintenance" or "Cleaning")
        {
            room.EffectiveStatus = room.Status;
        }
        else
        {
            room.EffectiveStatus = room.ActiveReservationStatus == "Pending" ? "Pending" : "Reserved";
        }
    }

    private static void AddRoomParameters(AppDbCommand command, Room room)
    {
        command.Parameters.AddWithValue("$roomNumber", room.RoomNumber.Trim());
        command.Parameters.AddWithValue("$roomType", room.RoomType.Trim());
        command.Parameters.AddWithValue("$pricePerNight", room.PricePerNight);
        command.Parameters.AddWithValue("$capacity", room.Capacity);
        command.Parameters.AddWithValue("$status", room.Status);
        command.Parameters.AddWithValue("$description", room.Description.Trim());
        command.Parameters.AddWithValue("$imagePath", room.ImagePath.Trim());
        command.Parameters.AddWithValue("$amenities", room.Amenities.Trim());
        command.Parameters.AddWithValue("$bedType", room.BedType.Trim());
        command.Parameters.AddWithValue("$rating", room.Rating);
    }
}
