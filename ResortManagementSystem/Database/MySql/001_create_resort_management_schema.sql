-- Resort Management System - MySQL schema
-- Target: MySQL 8.0+ / MariaDB 10.4+
-- Usage in phpMyAdmin:
--   1. Select the target database (for example: u621755393_resortMS).
--   2. Open the Import tab.
--   3. Choose this file and run the import.
-- This script does not CREATE or USE a database, which makes it suitable for shared hosting.

SET NAMES utf8mb4;
SET time_zone = '+00:00';
SET FOREIGN_KEY_CHECKS = 0;

CREATE TABLE IF NOT EXISTS `Rooms` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `RoomNumber` VARCHAR(50) NOT NULL,
    `RoomType` VARCHAR(100) NOT NULL,
    `PricePerNight` DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    `Capacity` INT NOT NULL DEFAULT 1,
    `Status` VARCHAR(40) NOT NULL DEFAULT 'Available',
    `Description` TEXT NOT NULL,
    `ImagePath` VARCHAR(1000) NOT NULL DEFAULT '',
    `Amenities` TEXT NOT NULL,
    `BedType` VARCHAR(100) NOT NULL DEFAULT '',
    `Rating` DECIMAL(4,2) NOT NULL DEFAULT 0.00,
    PRIMARY KEY (`Id`),
    KEY `IX_Rooms_RoomNumber` (`RoomNumber`),
    KEY `IX_Rooms_Status` (`Status`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `Guests` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `FullName` VARCHAR(255) NOT NULL DEFAULT '',
    `FirstName` VARCHAR(120) NOT NULL DEFAULT '',
    `LastName` VARCHAR(120) NOT NULL DEFAULT '',
    `ContactNumber` VARCHAR(50) NOT NULL DEFAULT '',
    `PhoneNumber` VARCHAR(50) NOT NULL DEFAULT '',
    `Email` VARCHAR(255) NOT NULL DEFAULT '',
    `Address` VARCHAR(500) NOT NULL DEFAULT '',
    `IdType` VARCHAR(100) NOT NULL DEFAULT '',
    `IdNumber` VARCHAR(150) NOT NULL DEFAULT '',
    `Notes` TEXT NOT NULL,
    PRIMARY KEY (`Id`),
    KEY `IX_Guests_Name` (`LastName`, `FirstName`),
    KEY `IX_Guests_Email` (`Email`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `Users` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `FirstName` VARCHAR(120) NOT NULL,
    `LastName` VARCHAR(120) NOT NULL,
    `Username` VARCHAR(120) NOT NULL,
    `Password` VARCHAR(500) NOT NULL,
    `Role` VARCHAR(50) NOT NULL,
    `ProfileImagePath` VARCHAR(1000) NOT NULL DEFAULT '',
    PRIMARY KEY (`Id`),
    UNIQUE KEY `UX_Users_Username` (`Username`),
    KEY `IX_Users_Role` (`Role`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `FoodPackages` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `PackageName` VARCHAR(200) NOT NULL,
    `Price` DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    `Description` TEXT NOT NULL,
    `IncludedItems` TEXT NOT NULL,
    `GoodForGuests` INT NOT NULL DEFAULT 1,
    `IsActive` TINYINT(1) NOT NULL DEFAULT 1,
    PRIMARY KEY (`Id`),
    KEY `IX_FoodPackages_Active_Name` (`IsActive`, `PackageName`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `Bookings` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `GuestId` INT NOT NULL,
    `RoomId` INT NOT NULL,
    `CheckInDate` DATE NOT NULL,
    `CheckOutDate` DATE NOT NULL,
    `Status` VARCHAR(40) NOT NULL,
    PRIMARY KEY (`Id`),
    KEY `IX_Bookings_GuestId` (`GuestId`),
    KEY `IX_Bookings_RoomId_Dates` (`RoomId`, `CheckInDate`, `CheckOutDate`),
    CONSTRAINT `FK_Bookings_Guests` FOREIGN KEY (`GuestId`) REFERENCES `Guests` (`Id`) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT `FK_Bookings_Rooms` FOREIGN KEY (`RoomId`) REFERENCES `Rooms` (`Id`) ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `Reservations` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `GuestId` INT NOT NULL,
    `RoomId` INT NOT NULL,
    `CheckInDate` DATE NOT NULL,
    `CheckOutDate` DATE NOT NULL,
    `CheckInTime` TIME NOT NULL DEFAULT '14:00:00',
    `CheckOutTime` TIME NOT NULL DEFAULT '12:00:00',
    `Nights` INT NOT NULL DEFAULT 1,
    `TotalAmount` DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    `Status` VARCHAR(40) NOT NULL DEFAULT 'Reserved',
    `Notes` TEXT NOT NULL,
    PRIMARY KEY (`Id`),
    KEY `IX_Reservations_GuestId` (`GuestId`),
    KEY `IX_Reservations_RoomId_Dates` (`RoomId`, `CheckInDate`, `CheckOutDate`),
    KEY `IX_Reservations_Status` (`Status`),
    CONSTRAINT `FK_Reservations_Guests` FOREIGN KEY (`GuestId`) REFERENCES `Guests` (`Id`) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT `FK_Reservations_Rooms` FOREIGN KEY (`RoomId`) REFERENCES `Rooms` (`Id`) ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `Payments` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `ReservationId` INT NOT NULL,
    `Amount` DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    `PaymentDate` DATE NOT NULL,
    `PaymentMethod` VARCHAR(80) NOT NULL,
    `ReferenceNumber` VARCHAR(200) NOT NULL DEFAULT '',
    `Notes` TEXT NOT NULL,
    PRIMARY KEY (`Id`),
    KEY `IX_Payments_ReservationId` (`ReservationId`),
    KEY `IX_Payments_PaymentDate` (`PaymentDate`),
    CONSTRAINT `FK_Payments_Reservations` FOREIGN KEY (`ReservationId`) REFERENCES `Reservations` (`Id`) ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `FoodCartItems` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `FoodPackageId` INT NOT NULL,
    `PackageName` VARCHAR(200) NOT NULL,
    `Quantity` INT NOT NULL DEFAULT 1,
    `UnitPrice` DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    PRIMARY KEY (`Id`),
    UNIQUE KEY `UX_FoodCartItems_FoodPackageId` (`FoodPackageId`),
    CONSTRAINT `FK_FoodCartItems_FoodPackages` FOREIGN KEY (`FoodPackageId`) REFERENCES `FoodPackages` (`Id`) ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `FoodOrders` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `GuestId` INT NOT NULL,
    `GuestName` VARCHAR(255) NOT NULL,
    `OrderDate` DATE NOT NULL,
    `TotalAmount` DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    `Status` VARCHAR(40) NOT NULL DEFAULT 'Pending',
    `PaymentStatus` VARCHAR(40) NOT NULL DEFAULT 'Unpaid',
    `Notes` TEXT NOT NULL,
    PRIMARY KEY (`Id`),
    KEY `IX_FoodOrders_GuestId` (`GuestId`),
    KEY `IX_FoodOrders_OrderDate` (`OrderDate`),
    KEY `IX_FoodOrders_Status` (`Status`, `PaymentStatus`),
    CONSTRAINT `FK_FoodOrders_Guests` FOREIGN KEY (`GuestId`) REFERENCES `Guests` (`Id`) ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `FoodOrderItems` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `FoodOrderId` INT NOT NULL,
    `FoodPackageId` INT NOT NULL,
    `PackageName` VARCHAR(200) NOT NULL,
    `Quantity` INT NOT NULL DEFAULT 1,
    `UnitPrice` DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    `Subtotal` DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    PRIMARY KEY (`Id`),
    KEY `IX_FoodOrderItems_OrderId` (`FoodOrderId`),
    KEY `IX_FoodOrderItems_PackageId` (`FoodPackageId`),
    CONSTRAINT `FK_FoodOrderItems_FoodOrders` FOREIGN KEY (`FoodOrderId`) REFERENCES `FoodOrders` (`Id`) ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT `FK_FoodOrderItems_FoodPackages` FOREIGN KEY (`FoodPackageId`) REFERENCES `FoodPackages` (`Id`) ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `FoodPayments` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `FoodOrderId` INT NOT NULL,
    `GuestName` VARCHAR(255) NOT NULL DEFAULT '',
    `Amount` DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    `PaymentDate` DATE NOT NULL,
    `PaymentMethod` VARCHAR(80) NOT NULL,
    `ReferenceNumber` VARCHAR(200) NOT NULL DEFAULT '',
    `Notes` TEXT NOT NULL,
    PRIMARY KEY (`Id`),
    KEY `IX_FoodPayments_OrderId` (`FoodOrderId`),
    KEY `IX_FoodPayments_PaymentDate` (`PaymentDate`),
    CONSTRAINT `FK_FoodPayments_FoodOrders` FOREIGN KEY (`FoodOrderId`) REFERENCES `FoodOrders` (`Id`) ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `AppSettings` (
    `Key` VARCHAR(150) NOT NULL,
    `Value` LONGTEXT NOT NULL,
    PRIMARY KEY (`Key`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;



-- RENTALS_AMENITIES_MODULE_V1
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
    CONSTRAINT FK_RentalBookings_Assets FOREIGN KEY (RentalAssetId) REFERENCES RentalAssets (Id) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT FK_RentalBookings_Guests FOREIGN KEY (GuestId) REFERENCES Guests (Id) ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Default login for a new, empty online database.
-- Change this password immediately after the first successful login.
INSERT INTO `Users` (`FirstName`, `LastName`, `Username`, `Password`, `Role`, `ProfileImagePath`)
SELECT 'System', 'Administrator', 'admin', 'admin123', 'Admin', ''
WHERE NOT EXISTS (SELECT 1 FROM `Users` WHERE LOWER(`Username`) = 'admin');

SET FOREIGN_KEY_CHECKS = 1;
