using ResortManagementSystem.DataAccess;
using ResortManagementSystem.Models;

namespace ResortManagementSystem.Services;

public class FoodPackageRepository
{
    private readonly string _connectionString;

    public FoodPackageRepository()
    {
        DatabaseService databaseService = new();
        _connectionString = databaseService.ConnectionString;
    }

    public List<FoodPackage> GetAllFoodPackages(string searchText = "", string statusFilter = "All")
    {
        List<FoodPackage> foodPackages = [];

        using AppDbConnection connection = new(_connectionString);
        connection.Open();

        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT Id, PackageName, Price, Description, IncludedItems, GoodForGuests, IsActive
            FROM FoodPackages
            WHERE ($searchText = ''
                   OR PackageName LIKE '%' || $searchText || '%'
                   OR Description LIKE '%' || $searchText || '%'
                   OR IncludedItems LIKE '%' || $searchText || '%')
              AND ($statusFilter = 'All'
                   OR ($statusFilter = 'Active' AND IsActive = 1)
                   OR ($statusFilter = 'Inactive' AND IsActive = 0))
            ORDER BY IsActive DESC, Price, PackageName;
            """;
        command.Parameters.AddWithValue("$searchText", searchText.Trim());
        command.Parameters.AddWithValue("$statusFilter", statusFilter);

        using AppDbDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            foodPackages.Add(new FoodPackage
            {
                Id = reader.GetInt32(0),
                PackageName = reader.GetString(1),
                Price = reader.GetDecimal(2),
                Description = reader.GetString(3),
                IncludedItems = reader.GetString(4),
                GoodForGuests = reader.GetInt32(5),
                IsActive = reader.GetInt32(6) == 1
            });
        }

        return foodPackages;
    }

    public void AddFoodPackage(FoodPackage foodPackage)
    {
        using AppDbConnection connection = new(_connectionString);
        connection.Open();

        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO FoodPackages (PackageName, Price, Description, IncludedItems, GoodForGuests, IsActive)
            VALUES ($packageName, $price, $description, $includedItems, $goodForGuests, $isActive);
            """;
        AddFoodPackageParameters(command, foodPackage);
        command.ExecuteNonQuery();
    }

    public void UpdateFoodPackage(FoodPackage foodPackage)
    {
        using AppDbConnection connection = new(_connectionString);
        connection.Open();

        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE FoodPackages
            SET PackageName = $packageName,
                Price = $price,
                Description = $description,
                IncludedItems = $includedItems,
                GoodForGuests = $goodForGuests,
                IsActive = $isActive
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$id", foodPackage.Id);
        AddFoodPackageParameters(command, foodPackage);
        command.ExecuteNonQuery();
    }

    public void DeleteFoodPackage(int id)
    {
        using AppDbConnection connection = new(_connectionString);
        connection.Open();

        using AppDbCommand command = connection.CreateCommand();
        command.CommandText = "DELETE FROM FoodPackages WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    private static void AddFoodPackageParameters(AppDbCommand command, FoodPackage foodPackage)
    {
        command.Parameters.AddWithValue("$packageName", foodPackage.PackageName.Trim());
        command.Parameters.AddWithValue("$price", foodPackage.Price);
        command.Parameters.AddWithValue("$description", foodPackage.Description.Trim());
        command.Parameters.AddWithValue("$includedItems", foodPackage.IncludedItems.Trim());
        command.Parameters.AddWithValue("$goodForGuests", foodPackage.GoodForGuests);
        command.Parameters.AddWithValue("$isActive", foodPackage.IsActive ? 1 : 0);
    }
}
