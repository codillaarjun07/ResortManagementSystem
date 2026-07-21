using Microsoft.Data.Sqlite;
using ResortManagementSystem.Models;

namespace ResortManagementSystem.Services;

public class UserRepository
{
    private readonly string _connectionString;

    public UserRepository()
    {
        DatabaseService databaseService = new();
        _connectionString = databaseService.ConnectionString;
    }

    public List<User> GetAllUsers()
    {
        List<User> users = [];

        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT Id, FirstName, LastName, Username, Password, Role, ProfileImagePath
            FROM Users
            ORDER BY LastName, FirstName;
            """;

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            users.Add(ReadUser(reader));
        }

        return users;
    }

    public User? GetByUsername(string username)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT Id, FirstName, LastName, Username, Password, Role, ProfileImagePath
            FROM Users
            WHERE lower(Username) = lower($username)
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$username", username.Trim());

        using SqliteDataReader reader = command.ExecuteReader();
        return reader.Read() ? ReadUser(reader) : null;
    }

    public bool ValidateLogin(string username, string password)
    {
        User? user = GetByUsername(username);
        return user is not null && user.Password == password;
    }

    public bool IsUsernameTaken(string username, int ignoredUserId = 0)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT COUNT(*)
            FROM Users
            WHERE lower(Username) = lower($username)
              AND Id <> $ignoredUserId;
            """;
        command.Parameters.AddWithValue("$username", username.Trim());
        command.Parameters.AddWithValue("$ignoredUserId", ignoredUserId);

        long count = (long)(command.ExecuteScalar() ?? 0L);
        return count > 0;
    }

    public int GetAdminCount()
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT COUNT(*)
            FROM Users
            WHERE lower(Role) = 'admin';
            """;

        return Convert.ToInt32(command.ExecuteScalar() ?? 0);
    }

    public void AddUser(User user)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO Users (FirstName, LastName, Username, Password, Role, ProfileImagePath)
            VALUES ($firstName, $lastName, $username, $password, $role, $profileImagePath);
            """;
        AddUserParameters(command, user);
        command.ExecuteNonQuery();
    }

    public void UpdateUser(User user)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE Users
            SET FirstName = $firstName,
                LastName = $lastName,
                Username = $username,
                Password = $password,
                Role = $role,
                ProfileImagePath = $profileImagePath
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$id", user.Id);
        AddUserParameters(command, user);
        command.ExecuteNonQuery();
    }

    public void DeleteUser(int id)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Users WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    private static User ReadUser(SqliteDataReader reader)
    {
        return new User
        {
            Id = reader.GetInt32(0),
            FirstName = reader.GetString(1),
            LastName = reader.GetString(2),
            Username = reader.GetString(3),
            Password = reader.GetString(4),
            Role = reader.GetString(5),
            ProfileImagePath = reader.GetString(6)
        };
    }

    private static void AddUserParameters(SqliteCommand command, User user)
    {
        command.Parameters.AddWithValue("$firstName", user.FirstName.Trim());
        command.Parameters.AddWithValue("$lastName", user.LastName.Trim());
        command.Parameters.AddWithValue("$username", user.Username.Trim());
        command.Parameters.AddWithValue("$password", user.Password);
        command.Parameters.AddWithValue("$role", user.Role);
        command.Parameters.AddWithValue("$profileImagePath", user.ProfileImagePath.Trim());
    }
}
