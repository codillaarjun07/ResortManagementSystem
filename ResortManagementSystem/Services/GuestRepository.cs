using ResortManagementSystem.DataAccess;
using ResortManagementSystem.Models;

namespace ResortManagementSystem.Services;

public class GuestRepository
{
    private readonly string _connectionString;

    public GuestRepository()
    {
        DatabaseService databaseService = new();
        _connectionString = databaseService.ConnectionString;
    }

    public List<Guest> GetAllGuest()
    {
        List<Guest> guests = [];

        using AppDbConnection connection = new(_connectionString);
        connection.Open();

        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                Id,
                FirstName,
                LastName,
                PhoneNumber,
                Email,
                Address,
                IdType,
                IdNumber,
                Notes,
                FullName,
                ContactNumber,
                IFNULL(AvatarPath, ''),
                IFNULL(PriorityStatus, 'Standard')
            FROM Guests
            ORDER BY LastName, FirstName;
            """;

        using AppDbDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            string firstName = reader.GetString(1);
            string lastName = reader.GetString(2);
            string phoneNumber = reader.GetString(3);
            string fullName = reader.GetString(9);
            string contactNumber = reader.GetString(10);

            if (string.IsNullOrWhiteSpace(firstName) && !string.IsNullOrWhiteSpace(fullName))
            {
                string[] nameParts = fullName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                firstName = nameParts.Length > 0 ? nameParts[0] : string.Empty;
                lastName = nameParts.Length > 1 ? nameParts[1] : lastName;
            }

            if (string.IsNullOrWhiteSpace(phoneNumber))
            {
                phoneNumber = contactNumber;
            }

            guests.Add(new Guest
            {
                Id = reader.GetInt32(0),
                FirstName = firstName,
                LastName = lastName,
                PhoneNumber = phoneNumber,
                Email = reader.GetString(4),
                Address = reader.GetString(5),
                IdType = reader.GetString(6),
                IdNumber = reader.GetString(7),
                Notes = reader.GetString(8),
                AvatarPath = reader.GetString(11),
                PriorityStatus = reader.GetString(12)
            });
        }

        return guests;
    }

    public void AddGuest(Guest guest)
    {
        using AppDbConnection connection = new(_connectionString);
        connection.Open();

        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO Guests (
                FullName,
                FirstName,
                LastName,
                ContactNumber,
                PhoneNumber,
                Email,
                Address,
                IdType,
                IdNumber,
                Notes,
                AvatarPath,
                PriorityStatus)
            VALUES (
                $fullName,
                $firstName,
                $lastName,
                $contactNumber,
                $phoneNumber,
                $email,
                $address,
                $idType,
                $idNumber,
                $notes,
                $avatarPath,
                $priorityStatus);
            """;
        AddGuestParameters(command, guest);
        command.ExecuteNonQuery();
    }

    public void UpdateGuest(Guest guest)
    {
        using AppDbConnection connection = new(_connectionString);
        connection.Open();

        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE Guests
            SET FullName = $fullName,
                FirstName = $firstName,
                LastName = $lastName,
                ContactNumber = $contactNumber,
                PhoneNumber = $phoneNumber,
                Email = $email,
                Address = $address,
                IdType = $idType,
                IdNumber = $idNumber,
                Notes = $notes,
                AvatarPath = $avatarPath,
                PriorityStatus = $priorityStatus
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$id", guest.Id);
        AddGuestParameters(command, guest);
        command.ExecuteNonQuery();
    }

    public void DeleteGuest(int id)
    {
        using AppDbConnection connection = new(_connectionString);
        connection.Open();

        using AppDbCommand command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Guests WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    private static void AddGuestParameters(AppDbCommand command, Guest guest)
    {
        string firstName = guest.FirstName.Trim();
        string lastName = guest.LastName.Trim();
        string phoneNumber = guest.PhoneNumber.Trim();
        string fullName = $"{firstName} {lastName}".Trim();

        command.Parameters.AddWithValue("$fullName", fullName);
        command.Parameters.AddWithValue("$firstName", firstName);
        command.Parameters.AddWithValue("$lastName", lastName);
        command.Parameters.AddWithValue("$contactNumber", phoneNumber);
        command.Parameters.AddWithValue("$phoneNumber", phoneNumber);
        command.Parameters.AddWithValue("$email", guest.Email.Trim());
        command.Parameters.AddWithValue("$address", guest.Address.Trim());
        command.Parameters.AddWithValue("$idType", guest.IdType.Trim());
        command.Parameters.AddWithValue("$idNumber", guest.IdNumber.Trim());
        command.Parameters.AddWithValue("$notes", guest.Notes.Trim());
        command.Parameters.AddWithValue("$avatarPath", guest.AvatarPath.Trim());
        command.Parameters.AddWithValue(
            "$priorityStatus",
            string.IsNullOrWhiteSpace(guest.PriorityStatus) ? "Standard" : guest.PriorityStatus.Trim());
    }
}
