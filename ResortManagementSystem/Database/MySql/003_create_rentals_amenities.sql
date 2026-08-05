-- RENTALS_AMENITIES_MODULE_V1
-- Optional migration for Online MySQL mode.
-- Select the Resort Management System database in phpMyAdmin, then import this file.

SET NAMES utf8mb4;
SET FOREIGN_KEY_CHECKS = 0;

CREATE TABLE IF NOT EXISTS RentalAssets (
    Id INT NOT NULL AUTO_INCREMENT,
    Name VARCHAR(150) NOT NULL,
    AssetType VARCHAR(80) NOT NULL DEFAULT 'Cottage',
    RateType VARCHAR(20) NOT NULL DEFAULT 'Daily',
    RateAmount DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    Capacity INT NOT NULL DEFAULT 1,
    Status VARCHAR(30) NOT NULL DEFAULT 'Available',
    Description TEXT NOT NULL,
    ImagePath VARCHAR(1000) NOT NULL DEFAULT '',
    Amenities TEXT NOT NULL,
    RentalRules TEXT NOT NULL,
    MinimumUnits INT NOT NULL DEFAULT 1,
    IsActive TINYINT(1) NOT NULL DEFAULT 1,
    CreatedAt DATETIME NOT NULL,
    UpdatedAt DATETIME NOT NULL,
    PRIMARY KEY (Id),
    UNIQUE KEY UX_RentalAssets_Name (Name),
    KEY IX_RentalAssets_Type_Status (AssetType, Status)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS RentalBookings (
    Id INT NOT NULL AUTO_INCREMENT,
    RentalAssetId INT NOT NULL,
    GuestId INT NOT NULL,
    StartAt DATETIME NOT NULL,
    EndAt DATETIME NOT NULL,
    Units INT NOT NULL DEFAULT 1,
    TotalAmount DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    Status VARCHAR(30) NOT NULL DEFAULT 'Reserved',
    Notes TEXT NOT NULL,
    CreatedAt DATETIME NOT NULL,
    UpdatedAt DATETIME NOT NULL,
    PRIMARY KEY (Id),
    KEY IX_RentalBookings_Asset_Window (RentalAssetId, StartAt, EndAt),
    KEY IX_RentalBookings_Status_End (Status, EndAt),
    KEY IX_RentalBookings_GuestId (GuestId),
    CONSTRAINT FK_RentalBookings_Assets FOREIGN KEY (RentalAssetId) REFERENCES RentalAssets (Id) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT FK_RentalBookings_Guests FOREIGN KEY (GuestId) REFERENCES Guests (Id) ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT IGNORE INTO RentalAssets
    (Name, AssetType, RateType, RateAmount, Capacity, Status, Description, ImagePath, Amenities, RentalRules, MinimumUnits, IsActive, CreatedAt, UpdatedAt)
VALUES
    ('Garden Cottage A', 'Cottage', 'Daily', 2800.00, 12, 'Available', 'Private garden cottage for family gatherings and day use.', '', 'Tables, chairs, power outlet, nearby comfort room', 'Observe quiet hours after 10:00 PM. Keep the area clean.', 1, 1, NOW(), NOW()),
    ('Poolside Gazebo', 'Gazebo', 'Hourly', 450.00, 8, 'Available', 'Open-air gazebo beside the swimming pool.', '', 'Table, seating, pool access', 'No glass containers near the pool. Maximum capacity must be observed.', 2, 1, NOW(), NOW()),
    ('Sunset Function Hall', 'Function Hall', 'Daily', 15000.00, 100, 'Available', 'Air-conditioned function venue for celebrations and corporate events.', '', 'Stage, sound system, tables, chairs, projector', 'Event program and supplier access must be coordinated in advance.', 1, 1, NOW(), NOW()),
    ('Picnic Hut 1', 'Picnic Hut', 'Hourly', 300.00, 6, 'Maintenance', 'Compact picnic hut near the playground.', '', 'Bench seating and grill area', 'Dispose of charcoal safely and clean the grill after use.', 3, 1, NOW(), NOW());

SET FOREIGN_KEY_CHECKS = 1;
