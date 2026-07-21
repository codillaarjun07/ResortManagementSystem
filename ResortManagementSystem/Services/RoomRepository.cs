using Microsoft.Data.Sqlite;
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

        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT Id, RoomNumber, RoomType, PricePerNight, Capacity, Status, Description, ImagePath, Amenities, BedType, Rating
            FROM Rooms
            ORDER BY RoomNumber;
            """;

        using SqliteDataReader reader = command.ExecuteReader();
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
                Description = reader.GetString(6),
                ImagePath = reader.GetString(7),
                Amenities = reader.GetString(8),
                BedType = reader.GetString(9),
                Rating = reader.GetDecimal(10)
            });
        }

        return rooms;
    }

    public void AddRoom(Room room)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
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
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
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
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Rooms WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    private static void AddRoomParameters(SqliteCommand command, Room room)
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
