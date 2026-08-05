using ResortManagementSystem.DataAccess;
using ResortManagementSystem.Models;

namespace ResortManagementSystem.Services;

public sealed class RentalAssetRepository
{
    private readonly string _connectionString;

    public RentalAssetRepository()
    {
        DatabaseService databaseService = new();
        _connectionString = databaseService.ConnectionString;
    }

    public List<RentalAsset> GetAllAssets()
    {
        List<RentalAsset> assets = [];
        using AppDbConnection connection = new(_connectionString);
        connection.Open();

        using (AppDbCommand command = connection.CreateCommand())
        {
            command.CommandText =
                """
                SELECT Id, Name, AssetType, RateType, RateAmount, Capacity, Status,
                       Description, ImagePath, Amenities, RentalRules, MinimumUnits, IsActive
                FROM RentalAssets
                WHERE IsActive = 1
                ORDER BY AssetType, Name;
                """;

            using AppDbDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                assets.Add(new RentalAsset
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    AssetType = reader.GetString(2),
                    RateType = reader.GetString(3),
                    RateAmount = reader.GetDecimal(4),
                    Capacity = reader.GetInt32(5),
                    Status = reader.GetString(6),
                    EffectiveStatus = reader.GetString(6),
                    Description = reader.GetString(7),
                    ImagePath = reader.GetString(8),
                    Amenities = reader.GetString(9),
                    RentalRules = reader.GetString(10),
                    MinimumUnits = reader.GetInt32(11),
                    IsActive = reader.GetBoolean(12)
                });
            }
        }

        DateTime now = DateTime.Now;
        foreach (RentalAsset asset in assets)
        {
            LoadOperationalStatus(connection, asset, now);
        }

        return assets;
    }

    public void AddAsset(RentalAsset asset)
    {
        ValidateAssetName(asset.Name, ignoredId: 0);
        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO RentalAssets (
                Name, AssetType, RateType, RateAmount, Capacity, Status, Description,
                ImagePath, Amenities, RentalRules, MinimumUnits, IsActive, CreatedAt, UpdatedAt)
            VALUES (
                $name, $assetType, $rateType, $rateAmount, $capacity, $status, $description,
                $imagePath, $amenities, $rentalRules, $minimumUnits, 1, $createdAt, $updatedAt);
            """;
        AddAssetParameters(command, asset);
        string now = ToDateTimeText(DateTime.Now);
        command.Parameters.AddWithValue("$createdAt", now);
        command.Parameters.AddWithValue("$updatedAt", now);
        command.ExecuteNonQuery();
    }

    public void UpdateAsset(RentalAsset asset)
    {
        ValidateAssetName(asset.Name, asset.Id);
        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE RentalAssets
            SET Name = $name,
                AssetType = $assetType,
                RateType = $rateType,
                RateAmount = $rateAmount,
                Capacity = $capacity,
                Status = $status,
                Description = $description,
                ImagePath = $imagePath,
                Amenities = $amenities,
                RentalRules = $rentalRules,
                MinimumUnits = $minimumUnits,
                UpdatedAt = $updatedAt
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$id", asset.Id);
        AddAssetParameters(command, asset);
        command.Parameters.AddWithValue("$updatedAt", ToDateTimeText(DateTime.Now));
        command.ExecuteNonQuery();
    }

    public void DeleteAsset(int id)
    {
        using AppDbConnection connection = new(_connectionString);
        connection.Open();

        using (AppDbCommand countCommand = connection.CreateCommand())
        {
            countCommand.CommandText = "SELECT COUNT(*) FROM RentalBookings WHERE RentalAssetId = $id;";
            countCommand.Parameters.AddWithValue("$id", id);
            long count = Convert.ToInt64(countCommand.ExecuteScalar() ?? 0L);
            if (count > 0)
            {
                throw new InvalidOperationException("This rental asset has booking history and cannot be deleted. Mark it as maintenance instead.");
            }
        }

        using AppDbCommand command = connection.CreateCommand();
        command.CommandText = "DELETE FROM RentalAssets WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public void SetOperationalStatus(int assetId, string status)
    {
        if (status is not ("Available" or "Maintenance"))
        {
            throw new InvalidOperationException("Operational status must be Available or Maintenance.");
        }

        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbTransaction transaction = connection.BeginTransaction();

        if (status == "Maintenance")
        {
            using AppDbCommand activeCommand = connection.CreateCommand();
            activeCommand.Transaction = transaction;
            activeCommand.CommandText =
                """
                SELECT COUNT(*)
                FROM RentalBookings
                WHERE RentalAssetId = $assetId
                  AND Status IN ('Reserved', 'Occupied')
                  AND EndAt > $now;
                """;
            activeCommand.Parameters.AddWithValue("$assetId", assetId);
            activeCommand.Parameters.AddWithValue("$now", ToDateTimeText(DateTime.Now));
            if (Convert.ToInt64(activeCommand.ExecuteScalar() ?? 0L) > 0)
            {
                throw new InvalidOperationException("Cancel or complete the active booking before setting this asset to maintenance.");
            }
        }

        using AppDbCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            UPDATE RentalAssets
            SET Status = $status, UpdatedAt = $updatedAt
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$updatedAt", ToDateTimeText(DateTime.Now));
        command.Parameters.AddWithValue("$id", assetId);
        command.ExecuteNonQuery();
        transaction.Commit();
    }

    public void CreateBooking(RentalBooking booking)
    {
        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbTransaction transaction = connection.BeginTransaction();

        if (connection.Provider == DatabaseProviderKind.MySql)
        {
            using AppDbCommand lockCommand = connection.CreateCommand();
            lockCommand.Transaction = transaction;
            lockCommand.CommandText = "SELECT Id FROM RentalAssets WHERE Id = $id FOR UPDATE;";
            lockCommand.Parameters.AddWithValue("$id", booking.RentalAssetId);
            _ = lockCommand.ExecuteScalar();
        }

        using (AppDbCommand statusCommand = connection.CreateCommand())
        {
            statusCommand.Transaction = transaction;
            statusCommand.CommandText = "SELECT Status FROM RentalAssets WHERE Id = $id;";
            statusCommand.Parameters.AddWithValue("$id", booking.RentalAssetId);
            string status = Convert.ToString(statusCommand.ExecuteScalar()) ?? string.Empty;
            if (string.IsNullOrWhiteSpace(status))
            {
                throw new InvalidOperationException("The selected rental asset no longer exists.");
            }
            if (status.Equals("Maintenance", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("The selected rental asset is currently under maintenance.");
            }
        }

        using (AppDbCommand overlapCommand = connection.CreateCommand())
        {
            overlapCommand.Transaction = transaction;
            overlapCommand.CommandText =
                """
                SELECT COUNT(*)
                FROM RentalBookings
                WHERE RentalAssetId = $assetId
                  AND Status IN ('Reserved', 'Occupied')
                  AND StartAt < $endAt
                  AND EndAt > $startAt;
                """;
            overlapCommand.Parameters.AddWithValue("$assetId", booking.RentalAssetId);
            overlapCommand.Parameters.AddWithValue("$startAt", ToDateTimeText(booking.StartAt));
            overlapCommand.Parameters.AddWithValue("$endAt", ToDateTimeText(booking.EndAt));
            if (Convert.ToInt64(overlapCommand.ExecuteScalar() ?? 0L) > 0)
            {
                throw new InvalidOperationException("This rental asset already has a reservation during the selected schedule.");
            }
        }

        using AppDbCommand insertCommand = connection.CreateCommand();
        insertCommand.Transaction = transaction;
        insertCommand.CommandText =
            """
            INSERT INTO RentalBookings (
                RentalAssetId, GuestId, StartAt, EndAt, Units, TotalAmount,
                Status, Notes, CreatedAt, UpdatedAt)
            VALUES (
                $assetId, $guestId, $startAt, $endAt, $units, $totalAmount,
                $status, $notes, $createdAt, $updatedAt);
            """;
        string now = ToDateTimeText(DateTime.Now);
        insertCommand.Parameters.AddWithValue("$assetId", booking.RentalAssetId);
        insertCommand.Parameters.AddWithValue("$guestId", booking.GuestId);
        insertCommand.Parameters.AddWithValue("$startAt", ToDateTimeText(booking.StartAt));
        insertCommand.Parameters.AddWithValue("$endAt", ToDateTimeText(booking.EndAt));
        insertCommand.Parameters.AddWithValue("$units", booking.Units);
        insertCommand.Parameters.AddWithValue("$totalAmount", booking.TotalAmount);
        insertCommand.Parameters.AddWithValue("$status", booking.Status);
        insertCommand.Parameters.AddWithValue("$notes", booking.Notes.Trim());
        insertCommand.Parameters.AddWithValue("$createdAt", now);
        insertCommand.Parameters.AddWithValue("$updatedAt", now);
        insertCommand.ExecuteNonQuery();
        transaction.Commit();
    }

    public void CheckIn(int assetId)
    {
        UpdateCurrentBookingStatus(assetId, "Reserved", "Occupied");
    }

    public void CheckOut(int assetId)
    {
        UpdateCurrentBookingStatus(assetId, "Occupied", "Completed");
    }

    public void CancelReservation(int assetId)
    {
        UpdateCurrentBookingStatus(assetId, "Reserved", "Cancelled");
    }

    private void UpdateCurrentBookingStatus(int assetId, string expectedStatus, string newStatus)
    {
        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbTransaction transaction = connection.BeginTransaction();

        using AppDbCommand selectCommand = connection.CreateCommand();
        selectCommand.Transaction = transaction;
        selectCommand.CommandText =
            """
            SELECT Id
            FROM RentalBookings
            WHERE RentalAssetId = $assetId
              AND Status = $expectedStatus
              AND EndAt > $now
            ORDER BY StartAt, Id
            LIMIT 1;
            """;
        selectCommand.Parameters.AddWithValue("$assetId", assetId);
        selectCommand.Parameters.AddWithValue("$expectedStatus", expectedStatus);
        selectCommand.Parameters.AddWithValue("$now", ToDateTimeText(DateTime.Now));
        object? bookingId = selectCommand.ExecuteScalar();
        if (bookingId is null)
        {
            throw new InvalidOperationException($"No {expectedStatus.ToLowerInvariant()} rental was found for this asset.");
        }

        using AppDbCommand updateCommand = connection.CreateCommand();
        updateCommand.Transaction = transaction;
        updateCommand.CommandText =
            """
            UPDATE RentalBookings
            SET Status = $newStatus, UpdatedAt = $updatedAt
            WHERE Id = $id AND Status = $expectedStatus;
            """;
        updateCommand.Parameters.AddWithValue("$newStatus", newStatus);
        updateCommand.Parameters.AddWithValue("$updatedAt", ToDateTimeText(DateTime.Now));
        updateCommand.Parameters.AddWithValue("$id", Convert.ToInt32(bookingId));
        updateCommand.Parameters.AddWithValue("$expectedStatus", expectedStatus);
        if (updateCommand.ExecuteNonQuery() == 0)
        {
            throw new InvalidOperationException("The rental status was changed by another user. Refresh and try again.");
        }

        transaction.Commit();
    }

    private void ValidateAssetName(string name, int ignoredId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("Rental asset name is required.");
        }

        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT COUNT(*)
            FROM RentalAssets
            WHERE lower(Name) = lower($name)
              AND Id <> $ignoredId;
            """;
        command.Parameters.AddWithValue("$name", name.Trim());
        command.Parameters.AddWithValue("$ignoredId", ignoredId);
        if (Convert.ToInt64(command.ExecuteScalar() ?? 0L) > 0)
        {
            throw new InvalidOperationException("A rental asset with this name already exists.");
        }
    }

    private static void LoadOperationalStatus(AppDbConnection connection, RentalAsset asset, DateTime now)
    {
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT b.Id, b.GuestId, b.Status, b.StartAt, b.EndAt, b.TotalAmount,
                   trim(COALESCE(NULLIF(g.FirstName, ''), '') || ' ' || COALESCE(NULLIF(g.LastName, ''), '')),
                   COALESCE(NULLIF(g.PhoneNumber, ''), NULLIF(g.ContactNumber, ''), ''),
                   IFNULL(g.Email, '')
            FROM RentalBookings b
            INNER JOIN Guests g ON g.Id = b.GuestId
            WHERE b.RentalAssetId = $assetId
              AND b.Status IN ('Reserved', 'Occupied')
              AND b.EndAt > $now
            ORDER BY
                CASE WHEN b.Status = 'Occupied' THEN 0 ELSE 1 END,
                b.StartAt,
                b.Id
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$assetId", asset.Id);
        command.Parameters.AddWithValue("$now", ToDateTimeText(now));

        using AppDbDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            asset.EffectiveStatus = asset.Status.Equals("Maintenance", StringComparison.OrdinalIgnoreCase)
                ? "Maintenance"
                : "Available";
            return;
        }

        asset.ActiveBookingId = reader.GetInt32(0);
        asset.ActiveGuestId = reader.GetInt32(1);
        asset.ActiveBookingStatus = reader.GetString(2);
        asset.ActiveStartAt = DateTime.Parse(reader.GetString(3));
        asset.ActiveEndAt = DateTime.Parse(reader.GetString(4));
        asset.ActiveTotalAmount = reader.GetDecimal(5);
        asset.ActiveGuestName = reader.GetString(6).Trim();
        asset.ActiveGuestContact = reader.GetString(7);
        asset.ActiveGuestEmail = reader.GetString(8);

        if (asset.ActiveBookingStatus == "Occupied")
        {
            asset.EffectiveStatus = "Occupied";
        }
        else if (asset.Status.Equals("Maintenance", StringComparison.OrdinalIgnoreCase))
        {
            asset.EffectiveStatus = "Maintenance";
        }
        else
        {
            asset.EffectiveStatus = "Reserved";
        }
    }

    private static void AddAssetParameters(AppDbCommand command, RentalAsset asset)
    {
        command.Parameters.AddWithValue("$name", asset.Name.Trim());
        command.Parameters.AddWithValue("$assetType", asset.AssetType.Trim());
        command.Parameters.AddWithValue("$rateType", asset.RateType);
        command.Parameters.AddWithValue("$rateAmount", asset.RateAmount);
        command.Parameters.AddWithValue("$capacity", asset.Capacity);
        command.Parameters.AddWithValue("$status", asset.Status);
        command.Parameters.AddWithValue("$description", asset.Description.Trim());
        command.Parameters.AddWithValue("$imagePath", asset.ImagePath.Trim());
        command.Parameters.AddWithValue("$amenities", asset.Amenities.Trim());
        command.Parameters.AddWithValue("$rentalRules", asset.RentalRules.Trim());
        command.Parameters.AddWithValue("$minimumUnits", asset.MinimumUnits);
    }

    private static string ToDateTimeText(DateTime value) => value.ToString("yyyy-MM-dd HH:mm:ss");
}
