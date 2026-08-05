-- Resort Management System - booking workflow and notifications
-- Import this file in phpMyAdmin after selecting the resort database.

SET NAMES utf8mb4;

ALTER TABLE `Reservations`
    ADD COLUMN IF NOT EXISTS `CreatedAt` DATETIME NULL,
    ADD COLUMN IF NOT EXISTS `UpdatedAt` DATETIME NULL,
    ADD COLUMN IF NOT EXISTS `ExpiresAt` DATETIME NULL,
    ADD COLUMN IF NOT EXISTS `StatusChangedAt` DATETIME NULL,
    ADD COLUMN IF NOT EXISTS `Version` INT NOT NULL DEFAULT 1;

UPDATE `Reservations`
SET `CreatedAt` = COALESCE(`CreatedAt`, UTC_TIMESTAMP()),
    `UpdatedAt` = COALESCE(`UpdatedAt`, UTC_TIMESTAMP()),
    `StatusChangedAt` = COALESCE(`StatusChangedAt`, UTC_TIMESTAMP()),
    `Version` = CASE WHEN `Version` < 1 THEN 1 ELSE `Version` END;

CREATE TABLE IF NOT EXISTS `Notifications` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `RecipientUserId` INT NULL,
    `Type` VARCHAR(80) NOT NULL,
    `Title` VARCHAR(200) NOT NULL,
    `Message` TEXT NOT NULL,
    `EntityType` VARCHAR(80) NOT NULL DEFAULT '',
    `EntityId` INT NOT NULL DEFAULT 0,
    `IsRead` TINYINT(1) NOT NULL DEFAULT 0,
    `CreatedAt` DATETIME NOT NULL,
    `ReadAt` DATETIME NULL,
    PRIMARY KEY (`Id`),
    KEY `IX_Notifications_Read_Created` (`IsRead`, `CreatedAt`),
    KEY `IX_Notifications_Entity` (`EntityType`, `EntityId`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `NotificationOutbox` (
    `Id` INT NOT NULL AUTO_INCREMENT,
    `EventType` VARCHAR(100) NOT NULL,
    `ReservationId` INT NOT NULL,
    `RecipientEmail` VARCHAR(255) NOT NULL,
    `Subject` VARCHAR(255) NOT NULL,
    `Body` TEXT NOT NULL,
    `Status` VARCHAR(30) NOT NULL DEFAULT 'Pending',
    `AttemptCount` INT NOT NULL DEFAULT 0,
    `NextAttemptAt` DATETIME NOT NULL,
    `CreatedAt` DATETIME NOT NULL,
    `SentAt` DATETIME NULL,
    `LastError` TEXT NOT NULL,
    `DeduplicationKey` VARCHAR(255) NOT NULL,
    PRIMARY KEY (`Id`),
    UNIQUE KEY `UX_NotificationOutbox_DeduplicationKey` (`DeduplicationKey`),
    KEY `IX_NotificationOutbox_Status_NextAttempt` (`Status`, `NextAttemptAt`),
    KEY `IX_NotificationOutbox_ReservationId` (`ReservationId`),
    CONSTRAINT `FK_NotificationOutbox_Reservations`
        FOREIGN KEY (`ReservationId`) REFERENCES `Reservations` (`Id`)
        ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
