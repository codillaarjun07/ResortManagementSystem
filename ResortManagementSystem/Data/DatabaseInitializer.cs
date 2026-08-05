using Microsoft.Data.Sqlite;

namespace ResortManagementSystem.Data;

public class DatabaseInitializer
{
    private readonly string _connectionString;

    public DatabaseInitializer(string connectionString)
    {
        _connectionString = connectionString;
    }

    public void Initialize()
    {
        using SqliteConnection connection = new(_connectionString);
        connection.Open();

        CreateTables(connection);
        EnsureRentalTables(connection);
        EnsureRoomsColumns(connection);
        EnsureGuestsColumns(connection);
        EnsureReservationsColumns(connection);
        EnsureReservationWorkflowColumns(connection);
        EnsureNotificationTables(connection);
        EnsurePaymentsColumns(connection);
        EnsureFoodPackageColumns(connection);
        EnsureUsersColumns(connection);
        BackfillGuestCompatibilityData(connection);
        BackfillReservationsFromBookings(connection);
        SeedRooms(connection);
        SeedGuests(connection);
        SeedPayments(connection);
        SeedFoodPackages(connection);
        SeedRentalAssets(connection);
        EnsureCompactSampleInventory(connection);
        SeedUsers(connection);
    }

    private static void CreateTables(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            CREATE TABLE IF NOT EXISTS Rooms (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                RoomNumber TEXT NOT NULL,
                RoomType TEXT NOT NULL,
                PricePerNight REAL NOT NULL DEFAULT 0,
                Capacity INTEGER NOT NULL DEFAULT 1,
                Status TEXT NOT NULL DEFAULT 'Available',
                Description TEXT NOT NULL DEFAULT '',
                ImagePath TEXT NOT NULL DEFAULT '',
                Amenities TEXT NOT NULL DEFAULT '',
                BedType TEXT NOT NULL DEFAULT '',
                Rating REAL NOT NULL DEFAULT 0
            );

            CREATE TABLE IF NOT EXISTS Guests (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FullName TEXT NOT NULL DEFAULT '',
                FirstName TEXT NOT NULL DEFAULT '',
                LastName TEXT NOT NULL DEFAULT '',
                ContactNumber TEXT NOT NULL DEFAULT '',
                PhoneNumber TEXT NOT NULL DEFAULT '',
                Email TEXT NOT NULL DEFAULT '',
                Address TEXT NOT NULL DEFAULT '',
                IdType TEXT NOT NULL DEFAULT '',
                IdNumber TEXT NOT NULL DEFAULT '',
                Notes TEXT NOT NULL DEFAULT '',
                AvatarPath TEXT NOT NULL DEFAULT '',
                PriorityStatus TEXT NOT NULL DEFAULT 'Standard'
            );

            CREATE TABLE IF NOT EXISTS Bookings (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                GuestId INTEGER NOT NULL,
                RoomId INTEGER NOT NULL,
                CheckInDate TEXT NOT NULL,
                CheckOutDate TEXT NOT NULL,
                Status TEXT NOT NULL,
                FOREIGN KEY (GuestId) REFERENCES Guests(Id),
                FOREIGN KEY (RoomId) REFERENCES Rooms(Id)
            );

            CREATE TABLE IF NOT EXISTS Reservations (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                GuestId INTEGER NOT NULL,
                RoomId INTEGER NOT NULL,
                CheckInDate TEXT NOT NULL,
                CheckOutDate TEXT NOT NULL,
                Nights INTEGER NOT NULL DEFAULT 1,
                TotalAmount REAL NOT NULL DEFAULT 0,
                Status TEXT NOT NULL DEFAULT 'Reserved',
                Notes TEXT NOT NULL DEFAULT '',
                FOREIGN KEY (GuestId) REFERENCES Guests(Id),
                FOREIGN KEY (RoomId) REFERENCES Rooms(Id)
            );

            CREATE TABLE IF NOT EXISTS Payments (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ReservationId INTEGER NOT NULL,
                Amount REAL NOT NULL DEFAULT 0,
                PaymentDate TEXT NOT NULL,
                PaymentMethod TEXT NOT NULL,
                ReferenceNumber TEXT NOT NULL DEFAULT '',
                Notes TEXT NOT NULL DEFAULT '',
                FOREIGN KEY (ReservationId) REFERENCES Reservations(Id)
            );

            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FirstName TEXT NOT NULL,
                LastName TEXT NOT NULL,
                Username TEXT NOT NULL UNIQUE,
                Password TEXT NOT NULL,
                Role TEXT NOT NULL,
                ProfileImagePath TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS FoodPackages (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                PackageName TEXT NOT NULL,
                Price REAL NOT NULL DEFAULT 0,
                Description TEXT NOT NULL DEFAULT '',
                IncludedItems TEXT NOT NULL DEFAULT '',
                GoodForGuests INTEGER NOT NULL DEFAULT 1,
                IsActive INTEGER NOT NULL DEFAULT 1
            );

            CREATE TABLE IF NOT EXISTS FoodCartItems (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FoodPackageId INTEGER NOT NULL UNIQUE,
                PackageName TEXT NOT NULL,
                Quantity INTEGER NOT NULL DEFAULT 1,
                UnitPrice REAL NOT NULL DEFAULT 0,
                FOREIGN KEY (FoodPackageId) REFERENCES FoodPackages(Id)
            );

            CREATE TABLE IF NOT EXISTS FoodOrders (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                GuestId INTEGER NOT NULL,
                GuestName TEXT NOT NULL,
                OrderDate TEXT NOT NULL,
                TotalAmount REAL NOT NULL DEFAULT 0,
                Status TEXT NOT NULL DEFAULT 'Pending',
                PaymentStatus TEXT NOT NULL DEFAULT 'Unpaid',
                Notes TEXT NOT NULL DEFAULT '',
                FOREIGN KEY (GuestId) REFERENCES Guests(Id)
            );

            CREATE TABLE IF NOT EXISTS FoodOrderItems (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FoodOrderId INTEGER NOT NULL,
                FoodPackageId INTEGER NOT NULL,
                PackageName TEXT NOT NULL,
                Quantity INTEGER NOT NULL DEFAULT 1,
                UnitPrice REAL NOT NULL DEFAULT 0,
                Subtotal REAL NOT NULL DEFAULT 0,
                FOREIGN KEY (FoodOrderId) REFERENCES FoodOrders(Id),
                FOREIGN KEY (FoodPackageId) REFERENCES FoodPackages(Id)
            );

            CREATE TABLE IF NOT EXISTS FoodPayments (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FoodOrderId INTEGER NOT NULL,
                GuestName TEXT NOT NULL DEFAULT '',
                Amount REAL NOT NULL DEFAULT 0,
                PaymentDate TEXT NOT NULL,
                PaymentMethod TEXT NOT NULL,
                ReferenceNumber TEXT NOT NULL DEFAULT '',
                Notes TEXT NOT NULL DEFAULT '',
                FOREIGN KEY (FoodOrderId) REFERENCES FoodOrders(Id)
            );

            CREATE TABLE IF NOT EXISTS AppSettings (
                Key TEXT PRIMARY KEY,
                Value TEXT NOT NULL DEFAULT ''
            );
            """;

        command.ExecuteNonQuery();
    }



    // RENTALS_AMENITIES_MODULE_V1
    private static void EnsureRentalTables(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            CREATE TABLE IF NOT EXISTS RentalAssets (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                AssetType TEXT NOT NULL DEFAULT 'Cottage',
                RateType TEXT NOT NULL DEFAULT 'Daily',
                RateAmount REAL NOT NULL DEFAULT 0,
                Capacity INTEGER NOT NULL DEFAULT 1,
                Status TEXT NOT NULL DEFAULT 'Available',
                Description TEXT NOT NULL DEFAULT '',
                ImagePath TEXT NOT NULL DEFAULT '',
                Amenities TEXT NOT NULL DEFAULT '',
                RentalRules TEXT NOT NULL DEFAULT '',
                MinimumUnits INTEGER NOT NULL DEFAULT 1,
                IsActive INTEGER NOT NULL DEFAULT 1,
                CreatedAt TEXT NOT NULL DEFAULT '',
                UpdatedAt TEXT NOT NULL DEFAULT ''
            );

            CREATE UNIQUE INDEX IF NOT EXISTS UX_RentalAssets_Name
            ON RentalAssets(Name COLLATE NOCASE);

            CREATE INDEX IF NOT EXISTS IX_RentalAssets_Type_Status
            ON RentalAssets(AssetType, Status);

            CREATE TABLE IF NOT EXISTS RentalBookings (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                RentalAssetId INTEGER NOT NULL,
                GuestId INTEGER NOT NULL,
                StartAt TEXT NOT NULL,
                EndAt TEXT NOT NULL,
                Units INTEGER NOT NULL DEFAULT 1,
                TotalAmount REAL NOT NULL DEFAULT 0,
                Status TEXT NOT NULL DEFAULT 'Reserved',
                Notes TEXT NOT NULL DEFAULT '',
                CreatedAt TEXT NOT NULL DEFAULT '',
                UpdatedAt TEXT NOT NULL DEFAULT '',
                FOREIGN KEY (RentalAssetId) REFERENCES RentalAssets(Id),
                FOREIGN KEY (GuestId) REFERENCES Guests(Id)
            );

            CREATE INDEX IF NOT EXISTS IX_RentalBookings_Asset_Window
            ON RentalBookings(RentalAssetId, StartAt, EndAt);

            CREATE INDEX IF NOT EXISTS IX_RentalBookings_Status_End
            ON RentalBookings(Status, EndAt);
            """;
        command.ExecuteNonQuery();
    }

    private static void SeedRentalAssets(SqliteConnection connection)
    {
        using SqliteCommand countCommand = connection.CreateCommand();
        countCommand.CommandText = "SELECT COUNT(*) FROM RentalAssets;";
        if (Convert.ToInt64(countCommand.ExecuteScalar() ?? 0L) > 0) return;

        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        using SqliteCommand seedCommand = connection.CreateCommand();
        seedCommand.CommandText =
            """
            INSERT INTO RentalAssets (
                Name, AssetType, RateType, RateAmount, Capacity, Status,
                Description, Amenities, RentalRules, MinimumUnits, IsActive, CreatedAt, UpdatedAt)
            VALUES
                ('Garden Cottage A', 'Cottage', 'Daily', 2800, 12, 'Available',
                 'Private garden cottage for family gatherings and day use.',
                 'Tables, chairs, power outlet, nearby comfort room',
                 'Observe quiet hours after 10:00 PM. Keep the area clean.', 1, 1, $now, $now),
                ('Poolside Gazebo', 'Gazebo', 'Hourly', 450, 8, 'Available',
                 'Open-air gazebo beside the swimming pool.',
                 'Table, seating, pool access',
                 'No glass containers near the pool. Maximum capacity must be observed.', 2, 1, $now, $now),
                ('Sunset Function Hall', 'Function Hall', 'Daily', 15000, 100, 'Available',
                 'Air-conditioned function venue for celebrations and corporate events.',
                 'Stage, sound system, tables, chairs, projector',
                 'Event program and supplier access must be coordinated in advance.', 1, 1, $now, $now),
                ('Picnic Hut 1', 'Picnic Hut', 'Hourly', 300, 6, 'Maintenance',
                 'Compact picnic hut near the playground.',
                 'Bench seating and grill area',
                 'Dispose of charcoal safely and clean the grill after use.', 3, 1, $now, $now);
            """;
        seedCommand.Parameters.AddWithValue("$now", now);
        seedCommand.ExecuteNonQuery();
    }

    private static void EnsureRoomsColumns(SqliteConnection connection)
    {
        AddColumnIfMissing(connection, "Rooms", "PricePerNight", "REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing(connection, "Rooms", "Capacity", "INTEGER NOT NULL DEFAULT 1");
        AddColumnIfMissing(connection, "Rooms", "Description", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Rooms", "ImagePath", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Rooms", "Amenities", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Rooms", "BedType", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Rooms", "Rating", "REAL NOT NULL DEFAULT 0");
    }

    private static void EnsureGuestsColumns(SqliteConnection connection)
    {
        AddColumnIfMissing(connection, "Guests", "FullName", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Guests", "FirstName", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Guests", "LastName", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Guests", "ContactNumber", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Guests", "PhoneNumber", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Guests", "Address", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Guests", "IdType", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Guests", "IdNumber", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Guests", "Notes", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Guests", "AvatarPath", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Guests", "PriorityStatus", "TEXT NOT NULL DEFAULT 'Standard'");
    }

    private static void EnsureReservationsColumns(SqliteConnection connection)
    {
        AddColumnIfMissing(connection, "Reservations", "Nights", "INTEGER NOT NULL DEFAULT 1");
        AddColumnIfMissing(connection, "Reservations", "TotalAmount", "REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing(connection, "Reservations", "Notes", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Reservations", "CheckInTime", "TEXT NOT NULL DEFAULT '14:00'");
        AddColumnIfMissing(connection, "Reservations", "CheckOutTime", "TEXT NOT NULL DEFAULT '12:00'");
    }

    private static void EnsureReservationWorkflowColumns(SqliteConnection connection)
    {
        AddColumnIfMissing(connection, "Reservations", "CreatedAt", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Reservations", "UpdatedAt", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Reservations", "ExpiresAt", "TEXT NULL");
        AddColumnIfMissing(connection, "Reservations", "StatusChangedAt", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Reservations", "Version", "INTEGER NOT NULL DEFAULT 1");

        using SqliteCommand backfill = connection.CreateCommand();
        backfill.CommandText =
            """
            UPDATE Reservations
            SET CreatedAt = CASE WHEN CreatedAt = '' THEN datetime('now') ELSE CreatedAt END,
                UpdatedAt = CASE WHEN UpdatedAt = '' THEN datetime('now') ELSE UpdatedAt END,
                StatusChangedAt = CASE WHEN StatusChangedAt = '' THEN datetime('now') ELSE StatusChangedAt END,
                Version = CASE WHEN Version < 1 THEN 1 ELSE Version END;
            CREATE INDEX IF NOT EXISTS IX_Reservations_Status_ExpiresAt
                ON Reservations(Status, ExpiresAt);
            """;
        backfill.ExecuteNonQuery();
    }

    private static void EnsureNotificationTables(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            CREATE TABLE IF NOT EXISTS Notifications (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                RecipientUserId INTEGER NULL,
                Type TEXT NOT NULL,
                Title TEXT NOT NULL,
                Message TEXT NOT NULL,
                EntityType TEXT NOT NULL DEFAULT '',
                EntityId INTEGER NOT NULL DEFAULT 0,
                IsRead INTEGER NOT NULL DEFAULT 0,
                CreatedAt TEXT NOT NULL,
                ReadAt TEXT NULL
            );

            CREATE INDEX IF NOT EXISTS IX_Notifications_Read_Created
                ON Notifications(IsRead, CreatedAt);

            CREATE TABLE IF NOT EXISTS NotificationOutbox (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                EventType TEXT NOT NULL,
                ReservationId INTEGER NOT NULL,
                RecipientEmail TEXT NOT NULL,
                Subject TEXT NOT NULL,
                Body TEXT NOT NULL,
                Status TEXT NOT NULL DEFAULT 'Pending',
                AttemptCount INTEGER NOT NULL DEFAULT 0,
                NextAttemptAt TEXT NOT NULL,
                CreatedAt TEXT NOT NULL,
                SentAt TEXT NULL,
                LastError TEXT NOT NULL DEFAULT '',
                DeduplicationKey TEXT NOT NULL UNIQUE,
                FOREIGN KEY (ReservationId) REFERENCES Reservations(Id) ON DELETE CASCADE
            );

            CREATE INDEX IF NOT EXISTS IX_NotificationOutbox_Status_NextAttempt
                ON NotificationOutbox(Status, NextAttemptAt);
            """;
        command.ExecuteNonQuery();
    }

    private static void EnsurePaymentsColumns(SqliteConnection connection)
    {
        AddColumnIfMissing(connection, "Payments", "ReferenceNumber", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Payments", "Notes", "TEXT NOT NULL DEFAULT ''");
    }

    private static void EnsureFoodPackageColumns(SqliteConnection connection)
    {
        AddColumnIfMissing(connection, "FoodPackages", "IsActive", "INTEGER NOT NULL DEFAULT 1");
    }

    private static void EnsureUsersColumns(SqliteConnection connection)
    {
        AddColumnIfMissing(connection, "Users", "ProfileImagePath", "TEXT NOT NULL DEFAULT ''");
    }



    // COMPACT_SAMPLE_INVENTORY_V1
    private static void EnsureCompactSampleInventory(SqliteConnection connection)
    {
        using (SqliteCommand appliedCommand = connection.CreateCommand())
        {
            appliedCommand.CommandText =
                "SELECT Value FROM AppSettings WHERE Key = 'CompactSampleInventoryV1' LIMIT 1;";
            string applied = Convert.ToString(appliedCommand.ExecuteScalar()) ?? string.Empty;
            if (applied == "1")
            {
                return;
            }
        }

        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        using (SqliteCommand roomCommand = connection.CreateCommand())
        {
            roomCommand.CommandText =
                """
                INSERT INTO Rooms (RoomNumber, RoomType, PricePerNight, Capacity, Status, Description, ImagePath, Amenities, BedType, Rating)
                SELECT '202', 'Deluxe', 4200, 4, 'Available', 'Deluxe room with balcony and garden view.', '', 'Wi-Fi, television, air conditioning, hot shower', 'King bed', 4.6
                WHERE (SELECT COUNT(*) FROM Rooms) < 10 AND NOT EXISTS (SELECT 1 FROM Rooms WHERE RoomNumber = '202');

                INSERT INTO Rooms (RoomNumber, RoomType, PricePerNight, Capacity, Status, Description, ImagePath, Amenities, BedType, Rating)
                SELECT '203', 'Family Room', 5600, 6, 'Available', 'Spacious family room for groups and longer stays.', '', 'Wi-Fi, refrigerator, television, dining table', '2 queen beds', 4.5
                WHERE (SELECT COUNT(*) FROM Rooms) < 10 AND NOT EXISTS (SELECT 1 FROM Rooms WHERE RoomNumber = '203');

                INSERT INTO Rooms (RoomNumber, RoomType, PricePerNight, Capacity, Status, Description, ImagePath, Amenities, BedType, Rating)
                SELECT '301', 'Standard', 2700, 2, 'Available', 'Quiet standard room near the garden wing.', '', 'Wi-Fi, television, air conditioning', 'Queen bed', 4.2
                WHERE (SELECT COUNT(*) FROM Rooms) < 10 AND NOT EXISTS (SELECT 1 FROM Rooms WHERE RoomNumber = '301');

                INSERT INTO Rooms (RoomNumber, RoomType, PricePerNight, Capacity, Status, Description, ImagePath, Amenities, BedType, Rating)
                SELECT '302', 'Deluxe', 4600, 4, 'Available', 'Modern deluxe room with a private seating area.', '', 'Wi-Fi, minibar, television, hot shower', 'King bed', 4.7
                WHERE (SELECT COUNT(*) FROM Rooms) < 10 AND NOT EXISTS (SELECT 1 FROM Rooms WHERE RoomNumber = '302');

                INSERT INTO Rooms (RoomNumber, RoomType, PricePerNight, Capacity, Status, Description, ImagePath, Amenities, BedType, Rating)
                SELECT '303', 'Family Suite', 6900, 6, 'Available', 'Two-zone family suite designed for group stays.', '', 'Wi-Fi, refrigerator, kitchenette, television', '2 queen beds and sofa bed', 4.8
                WHERE (SELECT COUNT(*) FROM Rooms) < 10 AND NOT EXISTS (SELECT 1 FROM Rooms WHERE RoomNumber = '303');

                INSERT INTO Rooms (RoomNumber, RoomType, PricePerNight, Capacity, Status, Description, ImagePath, Amenities, BedType, Rating)
                SELECT '401', 'Garden Villa', 8300, 8, 'Available', 'Private villa beside the landscaped garden.', '', 'Wi-Fi, kitchenette, veranda, refrigerator', '3 queen beds', 4.8
                WHERE (SELECT COUNT(*) FROM Rooms) < 10 AND NOT EXISTS (SELECT 1 FROM Rooms WHERE RoomNumber = '401');

                INSERT INTO Rooms (RoomNumber, RoomType, PricePerNight, Capacity, Status, Description, ImagePath, Amenities, BedType, Rating)
                SELECT '402', 'Pool Villa', 9600, 8, 'Available', 'Premium villa with convenient access to the pool.', '', 'Wi-Fi, kitchenette, veranda, pool access', '3 queen beds', 4.9
                WHERE (SELECT COUNT(*) FROM Rooms) < 10 AND NOT EXISTS (SELECT 1 FROM Rooms WHERE RoomNumber = '402');

                INSERT INTO Rooms (RoomNumber, RoomType, PricePerNight, Capacity, Status, Description, ImagePath, Amenities, BedType, Rating)
                SELECT '501', 'Barkada Room', 7300, 10, 'Available', 'Large shared room suited for barkada and team outings.', '', 'Wi-Fi, lockers, television, dining table', '5 double beds', 4.4
                WHERE (SELECT COUNT(*) FROM Rooms) < 10 AND NOT EXISTS (SELECT 1 FROM Rooms WHERE RoomNumber = '501');

                INSERT INTO Rooms (RoomNumber, RoomType, PricePerNight, Capacity, Status, Description, ImagePath, Amenities, BedType, Rating)
                SELECT '502', 'Honeymoon Suite', 7900, 2, 'Available', 'Private suite prepared for couples and special occasions.', '', 'Wi-Fi, bathtub, minibar, balcony', 'King bed', 4.9
                WHERE (SELECT COUNT(*) FROM Rooms) < 10 AND NOT EXISTS (SELECT 1 FROM Rooms WHERE RoomNumber = '502');

                INSERT INTO Rooms (RoomNumber, RoomType, PricePerNight, Capacity, Status, Description, ImagePath, Amenities, BedType, Rating)
                SELECT '601', 'Executive Suite', 10500, 4, 'Available', 'Executive suite with premium workspace and lounge.', '', 'Wi-Fi, work desk, minibar, smart television', 'King bed and sofa bed', 4.9
                WHERE (SELECT COUNT(*) FROM Rooms) < 10 AND NOT EXISTS (SELECT 1 FROM Rooms WHERE RoomNumber = '601');
                """;
            roomCommand.ExecuteNonQuery();
        }

        using (SqliteCommand rentalCommand = connection.CreateCommand())
        {
            rentalCommand.CommandText =
                """
                INSERT INTO RentalAssets (Name, AssetType, RateType, RateAmount, Capacity, Status, Description, ImagePath, Amenities, RentalRules, MinimumUnits, IsActive, CreatedAt, UpdatedAt)
                SELECT 'Seaside Cottage B', 'Cottage', 'Daily', 3200, 15, 'Available', 'Open cottage for family gatherings near the water.', '', 'Tables, chairs, power outlets, nearby comfort room', 'Keep the area clean and observe quiet hours after 10:00 PM.', 1, 1, $now, $now
                WHERE (SELECT COUNT(*) FROM RentalAssets) < 10 AND NOT EXISTS (SELECT 1 FROM RentalAssets WHERE Name = 'Seaside Cottage B');

                INSERT INTO RentalAssets (Name, AssetType, RateType, RateAmount, Capacity, Status, Description, ImagePath, Amenities, RentalRules, MinimumUnits, IsActive, CreatedAt, UpdatedAt)
                SELECT 'Family Cottage C', 'Cottage', 'Daily', 3500, 18, 'Available', 'Covered cottage suited for reunions and group meals.', '', 'Tables, chairs, sink, power outlets', 'Outside catering must be coordinated with resort staff.', 1, 1, $now, $now
                WHERE (SELECT COUNT(*) FROM RentalAssets) < 10 AND NOT EXISTS (SELECT 1 FROM RentalAssets WHERE Name = 'Family Cottage C');

                INSERT INTO RentalAssets (Name, AssetType, RateType, RateAmount, Capacity, Status, Description, ImagePath, Amenities, RentalRules, MinimumUnits, IsActive, CreatedAt, UpdatedAt)
                SELECT 'Event Gazebo', 'Gazebo', 'Hourly', 650, 20, 'Available', 'Garden gazebo for intimate celebrations and ceremonies.', '', 'Lighting, tables, chairs, nearby comfort room', 'Decorations must be removed after the event.', 3, 1, $now, $now
                WHERE (SELECT COUNT(*) FROM RentalAssets) < 10 AND NOT EXISTS (SELECT 1 FROM RentalAssets WHERE Name = 'Event Gazebo');

                INSERT INTO RentalAssets (Name, AssetType, RateType, RateAmount, Capacity, Status, Description, ImagePath, Amenities, RentalRules, MinimumUnits, IsActive, CreatedAt, UpdatedAt)
                SELECT 'Garden Gazebo', 'Gazebo', 'Hourly', 500, 12, 'Available', 'Shaded gazebo overlooking the landscaped garden.', '', 'Table, bench seating, power outlet', 'Maximum capacity and quiet-hour policies apply.', 2, 1, $now, $now
                WHERE (SELECT COUNT(*) FROM RentalAssets) < 10 AND NOT EXISTS (SELECT 1 FROM RentalAssets WHERE Name = 'Garden Gazebo');

                INSERT INTO RentalAssets (Name, AssetType, RateType, RateAmount, Capacity, Status, Description, ImagePath, Amenities, RentalRules, MinimumUnits, IsActive, CreatedAt, UpdatedAt)
                SELECT 'Grand Pavilion', 'Pavilion', 'Daily', 18500, 150, 'Available', 'Large covered pavilion for major celebrations and programs.', '', 'Stage, sound system, tables, chairs, preparation area', 'Suppliers and ingress schedules require advance approval.', 1, 1, $now, $now
                WHERE (SELECT COUNT(*) FROM RentalAssets) < 10 AND NOT EXISTS (SELECT 1 FROM RentalAssets WHERE Name = 'Grand Pavilion');

                INSERT INTO RentalAssets (Name, AssetType, RateType, RateAmount, Capacity, Status, Description, ImagePath, Amenities, RentalRules, MinimumUnits, IsActive, CreatedAt, UpdatedAt)
                SELECT 'Conference Hall', 'Function Hall', 'Daily', 12000, 70, 'Available', 'Air-conditioned venue for meetings, seminars, and workshops.', '', 'Projector, sound system, tables, chairs, Wi-Fi', 'Equipment requests must be submitted before the event.', 1, 1, $now, $now
                WHERE (SELECT COUNT(*) FROM RentalAssets) < 10 AND NOT EXISTS (SELECT 1 FROM RentalAssets WHERE Name = 'Conference Hall');

                INSERT INTO RentalAssets (Name, AssetType, RateType, RateAmount, Capacity, Status, Description, ImagePath, Amenities, RentalRules, MinimumUnits, IsActive, CreatedAt, UpdatedAt)
                SELECT 'Pool Cabana 1', 'Cabana', 'Hourly', 550, 8, 'Available', 'Private cabana beside the main swimming pool.', '', 'Lounge seating, table, pool access', 'No glass containers and no unattended children.', 2, 1, $now, $now
                WHERE (SELECT COUNT(*) FROM RentalAssets) < 10 AND NOT EXISTS (SELECT 1 FROM RentalAssets WHERE Name = 'Pool Cabana 1');

                INSERT INTO RentalAssets (Name, AssetType, RateType, RateAmount, Capacity, Status, Description, ImagePath, Amenities, RentalRules, MinimumUnits, IsActive, CreatedAt, UpdatedAt)
                SELECT 'Pool Cabana 2', 'Cabana', 'Hourly', 550, 8, 'Available', 'Poolside cabana with shaded seating for small groups.', '', 'Lounge seating, table, pool access', 'Observe pool safety rules at all times.', 2, 1, $now, $now
                WHERE (SELECT COUNT(*) FROM RentalAssets) < 10 AND NOT EXISTS (SELECT 1 FROM RentalAssets WHERE Name = 'Pool Cabana 2');

                INSERT INTO RentalAssets (Name, AssetType, RateType, RateAmount, Capacity, Status, Description, ImagePath, Amenities, RentalRules, MinimumUnits, IsActive, CreatedAt, UpdatedAt)
                SELECT 'Picnic Hut 2', 'Picnic Hut', 'Hourly', 350, 6, 'Available', 'Compact picnic hut close to the playground.', '', 'Bench seating, grill area', 'Clean the grill and dispose of charcoal safely.', 3, 1, $now, $now
                WHERE (SELECT COUNT(*) FROM RentalAssets) < 10 AND NOT EXISTS (SELECT 1 FROM RentalAssets WHERE Name = 'Picnic Hut 2');

                INSERT INTO RentalAssets (Name, AssetType, RateType, RateAmount, Capacity, Status, Description, ImagePath, Amenities, RentalRules, MinimumUnits, IsActive, CreatedAt, UpdatedAt)
                SELECT 'Outdoor Stage', 'Event Area', 'Daily', 9000, 200, 'Available', 'Open event area with a permanent stage for programs and performances.', '', 'Stage, basic lighting, power access', 'A weather contingency and safety plan are required.', 1, 1, $now, $now
                WHERE (SELECT COUNT(*) FROM RentalAssets) < 10 AND NOT EXISTS (SELECT 1 FROM RentalAssets WHERE Name = 'Outdoor Stage');
                """;
            rentalCommand.Parameters.AddWithValue("$now", now);
            rentalCommand.ExecuteNonQuery();
        }

        using SqliteCommand flagCommand = connection.CreateCommand();
        flagCommand.CommandText =
            "INSERT OR REPLACE INTO AppSettings (Key, Value) VALUES ('CompactSampleInventoryV1', '1');";
        flagCommand.ExecuteNonQuery();
    }

    private static void AddColumnIfMissing(
        SqliteConnection connection,
        string tableName,
        string columnName,
        string columnDefinition)
    {
        using SqliteCommand checkCommand = connection.CreateCommand();
        checkCommand.CommandText = $"PRAGMA table_info({tableName});";

        using SqliteDataReader reader = checkCommand.ExecuteReader();
        while (reader.Read())
        {
            if (reader.GetString(1).Equals(columnName, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }

        using SqliteCommand alterCommand = connection.CreateCommand();
        alterCommand.CommandText = $"ALTER TABLE {tableName} ADD COLUMN {columnName} {columnDefinition};";
        alterCommand.ExecuteNonQuery();
    }

    private static void BackfillGuestCompatibilityData(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE Guests
            SET
                FirstName = CASE
                    WHEN FirstName = '' AND instr(trim(FullName), ' ') > 0
                    THEN substr(trim(FullName), 1, instr(trim(FullName), ' ') - 1)
                    WHEN FirstName = ''
                    THEN trim(FullName)
                    ELSE FirstName
                END,
                LastName = CASE
                    WHEN LastName = '' AND instr(trim(FullName), ' ') > 0
                    THEN substr(trim(FullName), instr(trim(FullName), ' ') + 1)
                    ELSE LastName
                END,
                PhoneNumber = CASE
                    WHEN PhoneNumber = '' THEN ContactNumber
                    ELSE PhoneNumber
                END,
                ContactNumber = CASE
                    WHEN ContactNumber = '' THEN PhoneNumber
                    ELSE ContactNumber
                END,
                FullName = CASE
                    WHEN trim(FullName) = '' THEN trim(FirstName || ' ' || LastName)
                    ELSE FullName
                END;
            """;

        command.ExecuteNonQuery();
    }

    private static void BackfillReservationsFromBookings(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO Reservations (
                GuestId,
                RoomId,
                CheckInDate,
                CheckOutDate,
                Nights,
                TotalAmount,
                Status,
                Notes)
            SELECT
                b.GuestId,
                b.RoomId,
                b.CheckInDate,
                b.CheckOutDate,
                max(1, CAST(julianday(b.CheckOutDate) - julianday(b.CheckInDate) AS INTEGER)),
                max(1, CAST(julianday(b.CheckOutDate) - julianday(b.CheckInDate) AS INTEGER)) * IFNULL(r.PricePerNight, 0),
                b.Status,
                ''
            FROM Bookings b
            LEFT JOIN Rooms r ON r.Id = b.RoomId
            WHERE NOT EXISTS (
                SELECT 1
                FROM Reservations x
                WHERE x.GuestId = b.GuestId
                  AND x.RoomId = b.RoomId
                  AND x.CheckInDate = b.CheckInDate
                  AND x.CheckOutDate = b.CheckOutDate
            );
            """;

        command.ExecuteNonQuery();
    }

    private static void SeedRooms(SqliteConnection connection)
    {
        using SqliteCommand countCommand = connection.CreateCommand();
        countCommand.CommandText = "SELECT COUNT(*) FROM Rooms;";
        long roomCount = (long)(countCommand.ExecuteScalar() ?? 0L);

        if (roomCount > 0)
        {
            return;
        }

        using SqliteCommand seedCommand = connection.CreateCommand();
        seedCommand.CommandText =
            """
            INSERT INTO Rooms (RoomNumber, RoomType, PricePerNight, Capacity, Status, Description)
            VALUES
                ('101', 'Standard', 2500, 2, 'Available', 'Cozy standard room near the garden.'),
                ('102', 'Standard', 2500, 2, 'Occupied', 'Standard room with queen bed.'),
                ('201', 'Deluxe', 4200, 4, 'Available', 'Deluxe room with balcony view.'),
                ('301', 'Family Suite', 6800, 6, 'Maintenance', 'Spacious suite for family stays.');
            """;

        seedCommand.ExecuteNonQuery();
    }

    private static void SeedGuests(SqliteConnection connection)
    {
        using SqliteCommand countCommand = connection.CreateCommand();
        countCommand.CommandText = "SELECT COUNT(*) FROM Guests;";
        long guestCount = (long)(countCommand.ExecuteScalar() ?? 0L);

        if (guestCount > 0)
        {
            return;
        }

        using SqliteCommand seedCommand = connection.CreateCommand();
        seedCommand.CommandText =
            """
            INSERT INTO Guests (FirstName, LastName, FullName, ContactNumber, PhoneNumber, Email, Address, IdType, IdNumber, Notes)
            VALUES
                ('Maria', 'Santos', 'Maria Santos', '09171234567', '09171234567', 'maria.santos@example.com', 'Cebu City', 'Passport', 'P1234567', 'Prefers quiet rooms.'),
                ('Juan', 'Dela Cruz', 'Juan Dela Cruz', '09981234567', '09981234567', '', 'Mandaue City', 'Driver License', 'D7654321', 'Returning guest.'),
                ('Ana', 'Reyes', 'Ana Reyes', '09221234567', '09221234567', 'ana.reyes@example.com', 'Lapu-Lapu City', 'National ID', 'N11223344', '');
            """;

        seedCommand.ExecuteNonQuery();
    }

    private static void SeedPayments(SqliteConnection connection)
    {
        using SqliteCommand countCommand = connection.CreateCommand();
        countCommand.CommandText = "SELECT COUNT(*) FROM Payments;";
        long paymentCount = (long)(countCommand.ExecuteScalar() ?? 0L);

        if (paymentCount > 0)
        {
            return;
        }

        using SqliteCommand reservationCommand = connection.CreateCommand();
        reservationCommand.CommandText = "SELECT Id, TotalAmount FROM Reservations ORDER BY Id LIMIT 1;";

        using SqliteDataReader reader = reservationCommand.ExecuteReader();
        if (!reader.Read())
        {
            return;
        }

        int reservationId = reader.GetInt32(0);
        decimal amount = reader.GetDecimal(1);
        reader.Close();

        using SqliteCommand seedCommand = connection.CreateCommand();
        seedCommand.CommandText =
            """
            INSERT INTO Payments (ReservationId, Amount, PaymentDate, PaymentMethod, ReferenceNumber, Notes)
            VALUES ($reservationId, $amount, date('now', 'localtime'), 'Cash', '', 'Sample payment');
            """;
        seedCommand.Parameters.AddWithValue("$reservationId", reservationId);
        seedCommand.Parameters.AddWithValue("$amount", amount);
        seedCommand.ExecuteNonQuery();
    }

    private static void SeedUsers(SqliteConnection connection)
    {
        using SqliteCommand countCommand = connection.CreateCommand();
        countCommand.CommandText = "SELECT COUNT(*) FROM Users;";
        long userCount = (long)(countCommand.ExecuteScalar() ?? 0L);

        if (userCount > 0)
        {
            return;
        }

        using SqliteCommand seedCommand = connection.CreateCommand();
        seedCommand.CommandText =
            """
            INSERT INTO Users (FirstName, LastName, Username, Password, Role)
            VALUES ('System', 'Administrator', 'admin', 'admin123', 'Admin');
            """;

        seedCommand.ExecuteNonQuery();
    }

    private static void SeedFoodPackages(SqliteConnection connection)
    {
        using SqliteCommand countCommand = connection.CreateCommand();
        countCommand.CommandText = "SELECT COUNT(*) FROM FoodPackages;";
        long packageCount = (long)(countCommand.ExecuteScalar() ?? 0L);

        if (packageCount > 0)
        {
            return;
        }

        using SqliteCommand seedCommand = connection.CreateCommand();
        seedCommand.CommandText =
            """
            INSERT INTO FoodPackages (PackageName, Price, Description, IncludedItems, GoodForGuests, IsActive)
            VALUES
                ('Breakfast Package', 350, 'A light morning meal for guests starting the day at the resort.', 'Garlic rice, scrambled eggs, longganisa, fresh fruit, brewed coffee or juice', 1, 1),
                ('Lunch Package', 650, 'Balanced midday meal with local favorites and chilled drinks.', 'Steamed rice, grilled chicken, vegetable sides, soup, iced tea', 1, 1),
                ('Dinner Package', 850, 'Evening meal package for guests who prefer a complete resort dinner.', 'Rice, pork barbecue, grilled fish, pancit, dessert, bottled water', 1, 1),
                ('Full Board Package', 1750, 'Complete daily meal plan including breakfast, lunch, and dinner.', 'Breakfast set, lunch set, dinner set, snacks, coffee, juice, bottled water', 1, 1),
                ('Family Package', 4200, 'Shared catering set prepared for families and small groups.', 'Rice platter, fried chicken, grilled fish, pasta, vegetables, fruit platter, iced tea pitcher', 6, 1);
            """;

        seedCommand.ExecuteNonQuery();
    }
}
