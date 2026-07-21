using Microsoft.Data.Sqlite;
using ResortManagementSystem.Models;

namespace ResortManagementSystem.Services;

public class FoodOrderRepository
{
    private readonly string _connectionString;

    public FoodOrderRepository()
    {
        DatabaseService databaseService = new();
        _connectionString = databaseService.ConnectionString;
    }

    public List<FoodCartItem> GetCartItems()
    {
        List<FoodCartItem> items = [];

        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT Id, FoodPackageId, PackageName, Quantity, UnitPrice
            FROM FoodCartItems
            ORDER BY Id;
            """;

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            items.Add(new FoodCartItem
            {
                Id = reader.GetInt32(0),
                FoodPackageId = reader.GetInt32(1),
                PackageName = reader.GetString(2),
                Quantity = reader.GetInt32(3),
                UnitPrice = reader.GetDecimal(4)
            });
        }

        return items;
    }

    public void AddToCart(FoodPackage foodPackage)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO FoodCartItems (FoodPackageId, PackageName, Quantity, UnitPrice)
            VALUES ($foodPackageId, $packageName, 1, $unitPrice)
            ON CONFLICT(FoodPackageId) DO UPDATE SET
                Quantity = Quantity + 1,
                PackageName = excluded.PackageName,
                UnitPrice = excluded.UnitPrice;
            """;
        command.Parameters.AddWithValue("$foodPackageId", foodPackage.Id);
        command.Parameters.AddWithValue("$packageName", foodPackage.PackageName);
        command.Parameters.AddWithValue("$unitPrice", foodPackage.Price);
        command.ExecuteNonQuery();
    }

    public void UpdateCartQuantity(int cartItemId, int quantity)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "UPDATE FoodCartItems SET Quantity = $quantity WHERE Id = $id;";
        command.Parameters.AddWithValue("$quantity", Math.Max(1, quantity));
        command.Parameters.AddWithValue("$id", cartItemId);
        command.ExecuteNonQuery();
    }

    public void RemoveCartItem(int cartItemId)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "DELETE FROM FoodCartItems WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", cartItemId);
        command.ExecuteNonQuery();
    }

    public void ClearCart(SqliteConnection? existingConnection = null)
    {
        if (existingConnection is not null)
        {
            ClearCart(existingConnection, null);
            return;
        }

        using SqliteConnection connection = new(_connectionString);
        connection.Open();
        ClearCart(connection, null);
    }

    public int CreateOrder(int guestId, string guestName, string notes, List<FoodCartItem> cartItems)
    {
        if (cartItems.Count == 0)
        {
            return 0;
        }

        using SqliteConnection connection = new(_connectionString);
        connection.Open();
        using SqliteTransaction transaction = connection.BeginTransaction();

        decimal totalAmount = cartItems.Sum(item => item.Subtotal);

        using SqliteCommand orderCommand = connection.CreateCommand();
        orderCommand.Transaction = transaction;
        orderCommand.CommandText =
            """
            INSERT INTO FoodOrders (GuestId, GuestName, OrderDate, TotalAmount, Status, PaymentStatus, Notes)
            VALUES ($guestId, $guestName, date('now', 'localtime'), $totalAmount, 'Pending', 'Unpaid', $notes);
            """;
        orderCommand.Parameters.AddWithValue("$guestId", guestId);
        orderCommand.Parameters.AddWithValue("$guestName", guestName);
        orderCommand.Parameters.AddWithValue("$totalAmount", totalAmount);
        orderCommand.Parameters.AddWithValue("$notes", notes.Trim());
        orderCommand.ExecuteNonQuery();

        using SqliteCommand idCommand = connection.CreateCommand();
        idCommand.Transaction = transaction;
        idCommand.CommandText = "SELECT last_insert_rowid();";
        int orderId = Convert.ToInt32(idCommand.ExecuteScalar() ?? 0);

        foreach (FoodCartItem item in cartItems)
        {
            using SqliteCommand itemCommand = connection.CreateCommand();
            itemCommand.Transaction = transaction;
            itemCommand.CommandText =
                """
                INSERT INTO FoodOrderItems (FoodOrderId, FoodPackageId, PackageName, Quantity, UnitPrice, Subtotal)
                VALUES ($foodOrderId, $foodPackageId, $packageName, $quantity, $unitPrice, $subtotal);
                """;
            itemCommand.Parameters.AddWithValue("$foodOrderId", orderId);
            itemCommand.Parameters.AddWithValue("$foodPackageId", item.FoodPackageId);
            itemCommand.Parameters.AddWithValue("$packageName", item.PackageName);
            itemCommand.Parameters.AddWithValue("$quantity", item.Quantity);
            itemCommand.Parameters.AddWithValue("$unitPrice", item.UnitPrice);
            itemCommand.Parameters.AddWithValue("$subtotal", item.Subtotal);
            itemCommand.ExecuteNonQuery();
        }

        ClearCart(connection, transaction);
        transaction.Commit();
        return orderId;
    }

    public List<FoodOrder> GetFoodOrders()
    {
        List<FoodOrder> orders = [];

        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                o.Id,
                o.GuestId,
                o.GuestName,
                o.OrderDate,
                o.TotalAmount,
                o.Status,
                o.PaymentStatus,
                o.Notes,
                IFNULL(group_concat(i.PackageName || ' x' || i.Quantity, ', '), '') AS PackagesOrdered
            FROM FoodOrders o
            LEFT JOIN FoodOrderItems i ON i.FoodOrderId = o.Id
            GROUP BY o.Id
            ORDER BY o.OrderDate DESC, o.Id DESC;
            """;

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            orders.Add(new FoodOrder
            {
                Id = reader.GetInt32(0),
                GuestId = reader.GetInt32(1),
                GuestName = reader.GetString(2),
                OrderDate = DateTime.Parse(reader.GetString(3)),
                TotalAmount = reader.GetDecimal(4),
                Status = reader.GetString(5),
                PaymentStatus = reader.GetString(6),
                Notes = reader.GetString(7),
                PackagesOrdered = reader.GetString(8)
            });
        }

        return orders;
    }

    public List<FoodOrderItem> GetOrderItems(int foodOrderId)
    {
        List<FoodOrderItem> items = [];

        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT Id, FoodOrderId, FoodPackageId, PackageName, Quantity, UnitPrice, Subtotal
            FROM FoodOrderItems
            WHERE FoodOrderId = $foodOrderId
            ORDER BY Id;
            """;
        command.Parameters.AddWithValue("$foodOrderId", foodOrderId);

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            items.Add(new FoodOrderItem
            {
                Id = reader.GetInt32(0),
                FoodOrderId = reader.GetInt32(1),
                FoodPackageId = reader.GetInt32(2),
                PackageName = reader.GetString(3),
                Quantity = reader.GetInt32(4),
                UnitPrice = reader.GetDecimal(5),
                Subtotal = reader.GetDecimal(6)
            });
        }

        return items;
    }

    public void UpdateOrderStatus(int foodOrderId, string status)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "UPDATE FoodOrders SET Status = $status WHERE Id = $id;";
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$id", foodOrderId);
        command.ExecuteNonQuery();
    }

    public void DeleteOrder(int foodOrderId)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        using SqliteCommand deletePayments = connection.CreateCommand();
        deletePayments.CommandText = "DELETE FROM FoodPayments WHERE FoodOrderId = $id;";
        deletePayments.Parameters.AddWithValue("$id", foodOrderId);
        deletePayments.ExecuteNonQuery();

        using SqliteCommand deleteItems = connection.CreateCommand();
        deleteItems.CommandText = "DELETE FROM FoodOrderItems WHERE FoodOrderId = $id;";
        deleteItems.Parameters.AddWithValue("$id", foodOrderId);
        deleteItems.ExecuteNonQuery();

        using SqliteCommand deleteOrder = connection.CreateCommand();
        deleteOrder.CommandText = "DELETE FROM FoodOrders WHERE Id = $id;";
        deleteOrder.Parameters.AddWithValue("$id", foodOrderId);
        deleteOrder.ExecuteNonQuery();
    }

    public void AddPayment(FoodPayment payment)
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();
        using SqliteTransaction transaction = connection.BeginTransaction();

        using SqliteCommand paymentCommand = connection.CreateCommand();
        paymentCommand.Transaction = transaction;
        paymentCommand.CommandText =
            """
            INSERT INTO FoodPayments (FoodOrderId, GuestName, Amount, PaymentDate, PaymentMethod, ReferenceNumber, Notes)
            VALUES ($foodOrderId, $guestName, $amount, $paymentDate, $paymentMethod, $referenceNumber, $notes);
            """;
        paymentCommand.Parameters.AddWithValue("$foodOrderId", payment.FoodOrderId);
        paymentCommand.Parameters.AddWithValue("$guestName", payment.GuestName);
        paymentCommand.Parameters.AddWithValue("$amount", payment.Amount);
        paymentCommand.Parameters.AddWithValue("$paymentDate", payment.PaymentDate.ToString("yyyy-MM-dd"));
        paymentCommand.Parameters.AddWithValue("$paymentMethod", payment.PaymentMethod);
        paymentCommand.Parameters.AddWithValue("$referenceNumber", payment.ReferenceNumber.Trim());
        paymentCommand.Parameters.AddWithValue("$notes", payment.Notes.Trim());
        paymentCommand.ExecuteNonQuery();

        UpdatePaymentStatus(payment.FoodOrderId, connection, transaction);
        transaction.Commit();
    }

    private static void UpdatePaymentStatus(int foodOrderId, SqliteConnection connection, SqliteTransaction transaction)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            UPDATE FoodOrders
            SET PaymentStatus = CASE
                WHEN (SELECT IFNULL(SUM(Amount), 0) FROM FoodPayments WHERE FoodOrderId = $id) <= 0 THEN 'Unpaid'
                WHEN (SELECT IFNULL(SUM(Amount), 0) FROM FoodPayments WHERE FoodOrderId = $id) < TotalAmount THEN 'Partial'
                ELSE 'Paid'
            END
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$id", foodOrderId);
        command.ExecuteNonQuery();
    }

    private static void ClearCart(SqliteConnection connection, SqliteTransaction? transaction)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "DELETE FROM FoodCartItems;";
        command.ExecuteNonQuery();
    }
}
