using ResortManagementSystem.DataAccess;
using ResortManagementSystem.Models;

namespace ResortManagementSystem.Services;

public class ReservationRepository
{
    private static readonly HashSet<string> AllowedStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Pending", "Confirmed", "Reserved", "Checked In", "Checked Out", "Cancelled", "Expired"
    };

    private readonly string _connectionString;

    public ReservationRepository()
    {
        _connectionString = new DatabaseService().ConnectionString;
    }

    public List<Reservation> GetAllReservations()
    {
        List<Reservation> reservations = [];
        using AppDbConnection connection = new(_connectionString);
        connection.Open();

        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                res.Id,
                res.GuestId,
                res.RoomId,
                trim(COALESCE(NULLIF(g.FirstName, ''), '') || ' ' || COALESCE(NULLIF(g.LastName, ''), '')) AS GuestName,
                r.RoomNumber,
                r.RoomType,
                r.PricePerNight,
                res.CheckInDate,
                res.CheckOutDate,
                IFNULL(res.CheckInTime, '14:00'),
                IFNULL(res.CheckOutTime, '12:00'),
                res.Nights,
                res.TotalAmount,
                res.Status,
                res.Notes,
                COALESCE(NULLIF(g.PhoneNumber, ''), NULLIF(g.ContactNumber, ''), ''),
                IFNULL(g.Email, ''),
                IFNULL(g.Address, ''),
                IFNULL(g.IdType, ''),
                IFNULL(g.IdNumber, ''),
                IFNULL(g.Notes, ''),
                IFNULL((SELECT SUM(p.Amount) FROM Payments p WHERE p.ReservationId = res.Id), 0),
                IFNULL(g.FullName, ''),
                IFNULL(res.CreatedAt, ''),
                IFNULL(res.UpdatedAt, ''),
                IFNULL(res.ExpiresAt, ''),
                IFNULL(res.StatusChangedAt, ''),
                IFNULL(res.Version, 1)
            FROM Reservations res
            INNER JOIN Guests g ON g.Id = res.GuestId
            INNER JOIN Rooms r ON r.Id = res.RoomId
            ORDER BY date(res.CheckInDate) DESC, res.Id DESC;
            """;

        using AppDbDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            string guestName = reader.GetString(3).Trim();
            string legacyFullName = reader.GetString(22).Trim();
            reservations.Add(new Reservation
            {
                Id = reader.GetInt32(0),
                GuestId = reader.GetInt32(1),
                RoomId = reader.GetInt32(2),
                GuestName = string.IsNullOrWhiteSpace(guestName) ? legacyFullName : guestName,
                RoomNumber = reader.GetString(4),
                RoomType = reader.GetString(5),
                PricePerNight = reader.GetDecimal(6),
                CheckInDate = DateTime.Parse(reader.GetString(7)),
                CheckOutDate = DateTime.Parse(reader.GetString(8)),
                CheckInTime = reader.GetString(9),
                CheckOutTime = reader.GetString(10),
                Nights = reader.GetInt32(11),
                TotalAmount = reader.GetDecimal(12),
                Status = reader.GetString(13),
                Notes = reader.GetString(14),
                GuestPhoneNumber = reader.GetString(15),
                GuestEmail = reader.GetString(16),
                GuestAddress = reader.GetString(17),
                GuestIdType = reader.GetString(18),
                GuestIdNumber = reader.GetString(19),
                GuestNotes = reader.GetString(20),
                AmountPaid = reader.GetDecimal(21),
                CreatedAtUtc = ParseUtc(reader.GetString(23)),
                UpdatedAtUtc = ParseUtc(reader.GetString(24)),
                ExpiresAtUtc = ParseNullableUtc(reader.GetString(25)),
                StatusChangedAtUtc = ParseUtc(reader.GetString(26)),
                Version = reader.GetInt32(27)
            });
        }

        return reservations;
    }

    public List<Payment> GetPaymentsForReservation(int reservationId)
    {
        List<Payment> payments = [];
        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT Id, ReservationId, Amount, PaymentDate, PaymentMethod, ReferenceNumber, Notes
            FROM Payments
            WHERE ReservationId = $reservationId
            ORDER BY date(PaymentDate) DESC, Id DESC;
            """;
        command.Parameters.AddWithValue("$reservationId", reservationId);

        using AppDbDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            payments.Add(new Payment
            {
                Id = reader.GetInt32(0),
                ReservationId = reader.GetInt32(1),
                Amount = reader.GetDecimal(2),
                PaymentDate = DateTime.Parse(reader.GetString(3)),
                PaymentMethod = reader.GetString(4),
                ReferenceNumber = reader.GetString(5),
                Notes = reader.GetString(6)
            });
        }

        return payments;
    }

    public bool HasOverlappingReservation(
        int roomId,
        DateTime checkInDate,
        DateTime checkOutDate,
        int ignoredReservationId = 0)
    {
        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText = OverlapSql;
        AddOverlapParameters(command, roomId, checkInDate, checkOutDate, ignoredReservationId);
        return Convert.ToInt64(command.ExecuteScalar() ?? 0L) > 0;
    }

    public ReservationSaveResult SaveReservationAtomic(
        Reservation reservation,
        bool isEditing,
        int pendingExpirationMinutes = 30)
    {
        string validation = ValidateReservation(reservation, isEditing);
        if (!string.IsNullOrEmpty(validation)) return ReservationSaveResult.Fail(validation);

        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbTransaction transaction = connection.BeginTransaction();

        try
        {
            ExistingState? existing = null;
            if (isEditing)
            {
                existing = GetExistingState(connection, transaction, reservation.Id, lockRow: true);
                if (existing is null)
                {
                    transaction.Rollback();
                    return ReservationSaveResult.Fail("The reservation no longer exists.");
                }

                if (reservation.Version != existing.Version)
                {
                    transaction.Rollback();
                    return ReservationSaveResult.Fail("This reservation was changed by another user. Refresh and try again.");
                }
            }

            int[] roomIds = existing is null || existing.RoomId == reservation.RoomId
                ? [reservation.RoomId]
                : [existing.RoomId, reservation.RoomId];
            foreach (int roomId in roomIds.Distinct().OrderBy(x => x))
                AcquireRoomLock(connection, transaction, roomId);

            if (HasOverlapInternal(
                    connection,
                    transaction,
                    reservation.RoomId,
                    reservation.CheckInDate,
                    reservation.CheckOutDate,
                    isEditing ? reservation.Id : 0))
            {
                transaction.Rollback();
                return ReservationSaveResult.Fail("This room already has an active reservation for the selected dates.");
            }

            string status = NormalizeStatus(reservation.Status);
            DateTime now = DateTime.UtcNow;
            string nowText = UtcText(now);
            string expiresText = status == "Pending"
                ? UtcText(now.AddMinutes(Math.Clamp(pendingExpirationMinutes, 5, 1440)))
                : string.Empty;

            int savedId;
            int savedVersion;
            string previousStatus = existing?.Status ?? string.Empty;

            if (isEditing &&
                !string.Equals(previousStatus, status, StringComparison.OrdinalIgnoreCase) &&
                !IsTransitionAllowed(previousStatus, status))
            {
                transaction.Rollback();
                return ReservationSaveResult.Fail($"Status cannot change from {previousStatus} to {status}.");
            }

            if (!isEditing)
            {
                using AppDbCommand command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText =
                    """
                    INSERT INTO Reservations (
                        GuestId, RoomId, CheckInDate, CheckOutDate, CheckInTime, CheckOutTime,
                        Nights, TotalAmount, Status, Notes,
                        CreatedAt, UpdatedAt, ExpiresAt, StatusChangedAt, Version)
                    VALUES (
                        $guestId, $roomId, $checkInDate, $checkOutDate, $checkInTime, $checkOutTime,
                        $nights, $totalAmount, $status, $notes,
                        $createdAt, $updatedAt, $expiresAt, $statusChangedAt, 1);
                    """;
                AddReservationParameters(command, reservation, status);
                command.Parameters.AddWithValue("$createdAt", nowText);
                command.Parameters.AddWithValue("$updatedAt", nowText);
                command.Parameters.AddWithValue("$expiresAt", string.IsNullOrEmpty(expiresText) ? DBNull.Value : expiresText);
                command.Parameters.AddWithValue("$statusChangedAt", nowText);
                command.ExecuteNonQuery();

                using AppDbCommand idCommand = connection.CreateCommand();
                idCommand.Transaction = transaction;
                idCommand.CommandText = "SELECT last_insert_rowid();";
                savedId = Convert.ToInt32(idCommand.ExecuteScalar() ?? 0);
                savedVersion = 1;
            }
            else
            {
                bool statusChanged = !string.Equals(previousStatus, status, StringComparison.OrdinalIgnoreCase);
                using AppDbCommand command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText =
                    """
                    UPDATE Reservations
                    SET GuestId = $guestId,
                        RoomId = $roomId,
                        CheckInDate = $checkInDate,
                        CheckOutDate = $checkOutDate,
                        CheckInTime = $checkInTime,
                        CheckOutTime = $checkOutTime,
                        Nights = $nights,
                        TotalAmount = $totalAmount,
                        Status = $status,
                        Notes = $notes,
                        UpdatedAt = $updatedAt,
                        ExpiresAt = $expiresAt,
                        StatusChangedAt = $statusChangedAt,
                        Version = Version + 1
                    WHERE Id = $id AND Version = $expectedVersion;
                    """;
                command.Parameters.AddWithValue("$id", reservation.Id);
                command.Parameters.AddWithValue("$expectedVersion", reservation.Version);
                AddReservationParameters(command, reservation, status);
                command.Parameters.AddWithValue("$updatedAt", nowText);
                command.Parameters.AddWithValue("$expiresAt", string.IsNullOrEmpty(expiresText) ? DBNull.Value : expiresText);
                command.Parameters.AddWithValue(
                    "$statusChangedAt",
                    statusChanged ? nowText : existing!.StatusChangedAt);

                if (command.ExecuteNonQuery() != 1)
                {
                    transaction.Rollback();
                    return ReservationSaveResult.Fail("This reservation was changed by another user. Refresh and try again.");
                }

                savedId = reservation.Id;
                savedVersion = reservation.Version + 1;
            }

            GuestContact guest = GetGuestContact(connection, transaction, reservation.GuestId);

            if (!isEditing)
            {
                QueueAdminNotification(
                    connection,
                    transaction,
                    "NewBooking",
                    "New booking received",
                    $"{guest.Name} created a {status.ToLowerInvariant()} reservation for room {GetRoomNumber(connection, transaction, reservation.RoomId)}.",
                    savedId,
                    nowText);
            }

            if (!isEditing || !string.Equals(previousStatus, status, StringComparison.OrdinalIgnoreCase))
            {
                QueueGuestStatusNotification(
                    connection,
                    transaction,
                    savedId,
                    savedVersion,
                    guest,
                    status,
                    reservation.CheckInDate,
                    reservation.CheckOutDate,
                    nowText);
            }

            if (existing is not null && existing.RoomId != reservation.RoomId)
                SetRoomAvailableIfNoActiveReservations(connection, transaction, existing.RoomId);

            UpdateRoomStatus(connection, transaction, reservation.RoomId, status);
            transaction.Commit();

            reservation.Id = savedId;
            reservation.Version = savedVersion;
            reservation.Status = status;
            reservation.UpdatedAtUtc = now;
            reservation.ExpiresAtUtc = string.IsNullOrEmpty(expiresText) ? null : now.AddMinutes(pendingExpirationMinutes);
            return ReservationSaveResult.Ok(savedId, savedVersion);
        }
        catch (Exception ex)
        {
            try { transaction.Rollback(); } catch { }
            return ReservationSaveResult.Fail("Could not save reservation: " + ex.Message);
        }
    }

    public ReservationSaveResult UpdateReservationStatusAtomic(
        int reservationId,
        int expectedVersion,
        string newStatus)
    {
        string normalizedStatus = NormalizeStatus(newStatus);
        if (!AllowedStatuses.Contains(normalizedStatus))
            return ReservationSaveResult.Fail("The requested reservation status is invalid.");

        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbTransaction transaction = connection.BeginTransaction();

        try
        {
            StatusSnapshot? snapshot = GetStatusSnapshot(connection, transaction, reservationId, lockRow: true);
            if (snapshot is null)
            {
                transaction.Rollback();
                return ReservationSaveResult.Fail("The reservation no longer exists.");
            }

            if (snapshot.Version != expectedVersion)
            {
                transaction.Rollback();
                return ReservationSaveResult.Fail("This reservation was changed by another user. Refresh and try again.");
            }

            if (!IsTransitionAllowed(snapshot.Status, normalizedStatus))
            {
                transaction.Rollback();
                return ReservationSaveResult.Fail($"Status cannot change from {snapshot.Status} to {normalizedStatus}.");
            }

            AcquireRoomLock(connection, transaction, snapshot.RoomId);
            string nowText = UtcText(DateTime.UtcNow);

            using AppDbCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText =
                """
                UPDATE Reservations
                SET Status = $status,
                    UpdatedAt = $updatedAt,
                    StatusChangedAt = $statusChangedAt,
                    ExpiresAt = NULL,
                    Version = Version + 1
                WHERE Id = $id AND Version = $expectedVersion;
                """;
            command.Parameters.AddWithValue("$status", normalizedStatus);
            command.Parameters.AddWithValue("$updatedAt", nowText);
            command.Parameters.AddWithValue("$statusChangedAt", nowText);
            command.Parameters.AddWithValue("$id", reservationId);
            command.Parameters.AddWithValue("$expectedVersion", expectedVersion);
            if (command.ExecuteNonQuery() != 1)
            {
                transaction.Rollback();
                return ReservationSaveResult.Fail("This reservation was changed by another user. Refresh and try again.");
            }

            int nextVersion = expectedVersion + 1;
            QueueAdminNotification(
                connection,
                transaction,
                "ReservationStatusChanged",
                "Reservation status updated",
                $"Reservation #{reservationId} for {snapshot.Guest.Name} changed from {snapshot.Status} to {normalizedStatus}.",
                reservationId,
                nowText);
            QueueGuestStatusNotification(
                connection,
                transaction,
                reservationId,
                nextVersion,
                snapshot.Guest,
                normalizedStatus,
                snapshot.CheckInDate,
                snapshot.CheckOutDate,
                nowText);
            UpdateRoomStatus(connection, transaction, snapshot.RoomId, normalizedStatus);
            transaction.Commit();
            return ReservationSaveResult.Ok(reservationId, nextVersion, $"Reservation marked as {normalizedStatus}.");
        }
        catch (Exception ex)
        {
            try { transaction.Rollback(); } catch { }
            return ReservationSaveResult.Fail("Could not update reservation status: " + ex.Message);
        }
    }

    public int ExpireAbandonedPendingReservations(int limit = 100)
    {
        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbTransaction transaction = connection.BeginTransaction();
        string nowText = UtcText(DateTime.UtcNow);
        List<StatusSnapshot> expired = [];

        using (AppDbCommand command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText =
                """
                SELECT res.Id, res.RoomId, res.Status, res.Version,
                       res.CheckInDate, res.CheckOutDate,
                       trim(COALESCE(NULLIF(g.FirstName, ''), '') || ' ' || COALESCE(NULLIF(g.LastName, ''), '')),
                       IFNULL(g.Email, '')
                FROM Reservations res
                INNER JOIN Guests g ON g.Id = res.GuestId
                WHERE res.Status = 'Pending'
                  AND res.ExpiresAt IS NOT NULL
                  AND res.ExpiresAt <= $now
                ORDER BY res.ExpiresAt, res.Id
                LIMIT $limit
                """ + (connection.Provider == DatabaseProviderKind.MySql ? " FOR UPDATE;" : ";");
            command.Parameters.AddWithValue("$now", nowText);
            command.Parameters.AddWithValue("$limit", Math.Clamp(limit, 1, 500));
            using AppDbDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                expired.Add(new StatusSnapshot(
                    reader.GetInt32(0),
                    reader.GetInt32(1),
                    reader.GetString(2),
                    reader.GetInt32(3),
                    DateTime.Parse(reader.GetString(4)),
                    DateTime.Parse(reader.GetString(5)),
                    new GuestContact(reader.GetString(6).Trim(), reader.GetString(7))));
            }
        }

        int changed = 0;
        foreach (StatusSnapshot row in expired)
        {
            using AppDbCommand update = connection.CreateCommand();
            update.Transaction = transaction;
            update.CommandText =
                """
                UPDATE Reservations
                SET Status = 'Expired', UpdatedAt = $now, StatusChangedAt = $now,
                    ExpiresAt = NULL, Version = Version + 1
                WHERE Id = $id AND Status = 'Pending' AND Version = $version;
                """;
            update.Parameters.AddWithValue("$now", nowText);
            update.Parameters.AddWithValue("$id", row.Id);
            update.Parameters.AddWithValue("$version", row.Version);
            if (update.ExecuteNonQuery() != 1) continue;

            int nextVersion = row.Version + 1;
            QueueAdminNotification(
                connection,
                transaction,
                "ReservationExpired",
                "Pending reservation expired",
                $"Reservation #{row.Id} for {row.Guest.Name} expired automatically.",
                row.Id,
                nowText);
            QueueGuestStatusNotification(
                connection,
                transaction,
                row.Id,
                nextVersion,
                row.Guest,
                "Expired",
                row.CheckInDate,
                row.CheckOutDate,
                nowText);
            SetRoomAvailableIfNoActiveReservations(connection, transaction, row.RoomId);
            changed++;
        }

        transaction.Commit();
        return changed;
    }

    public void AddReservation(Reservation reservation)
    {
        ReservationSaveResult result = SaveReservationAtomic(reservation, isEditing: false);
        if (!result.Success) throw new InvalidOperationException(result.Message);
    }

    public void UpdateReservation(Reservation reservation)
    {
        ReservationSaveResult result = SaveReservationAtomic(reservation, isEditing: true);
        if (!result.Success) throw new InvalidOperationException(result.Message);
    }

    public void UpdateReservationStatus(int reservationId, string status)
    {
        ExistingState? state;
        using (AppDbConnection connection = new(_connectionString))
        {
            connection.Open();
            state = GetExistingState(connection, null, reservationId, lockRow: false);
        }
        if (state is null) return;
        ReservationSaveResult result = UpdateReservationStatusAtomic(reservationId, state.Version, status);
        if (!result.Success) throw new InvalidOperationException(result.Message);
    }

    public void DeleteReservation(int id)
    {
        using AppDbConnection connection = new(_connectionString);
        connection.Open();
        using AppDbTransaction transaction = connection.BeginTransaction();
        ExistingState? existing = GetExistingState(connection, transaction, id, lockRow: true);
        if (existing is null)
        {
            transaction.Rollback();
            return;
        }

        AcquireRoomLock(connection, transaction, existing.RoomId);
        using AppDbCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "DELETE FROM Reservations WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
        SetRoomAvailableIfNoActiveReservations(connection, transaction, existing.RoomId);
        transaction.Commit();
    }

    private static string ValidateReservation(Reservation reservation, bool isEditing)
    {
        if (isEditing && reservation.Id <= 0) return "A valid reservation is required.";
        if (reservation.GuestId <= 0) return "Guest is required.";
        if (reservation.RoomId <= 0) return "Room is required.";
        if (reservation.CheckOutDate.Date <= reservation.CheckInDate.Date)
            return "Check-out date must be after check-in date.";
        if (!isEditing && reservation.CheckInDate.Date < DateTime.Today)
            return "Check-in date cannot be in the past.";
        if (reservation.Nights <= 0) return "The reservation must contain at least one night.";
        if (reservation.TotalAmount < 0) return "Total amount cannot be negative.";
        string normalizedStatus = NormalizeStatus(reservation.Status);
        if (!AllowedStatuses.Contains(normalizedStatus))
            return "The selected reservation status is invalid.";
        if (!isEditing && normalizedStatus is not ("Pending" or "Confirmed"))
            return "New reservations must start as Pending or Confirmed.";
        return string.Empty;
    }

    private static bool HasOverlapInternal(
        AppDbConnection connection,
        AppDbTransaction transaction,
        int roomId,
        DateTime checkInDate,
        DateTime checkOutDate,
        int ignoredReservationId)
    {
        using AppDbCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = OverlapSql;
        AddOverlapParameters(command, roomId, checkInDate, checkOutDate, ignoredReservationId);
        return Convert.ToInt64(command.ExecuteScalar() ?? 0L) > 0;
    }

    private const string OverlapSql =
        """
        SELECT COUNT(*)
        FROM Reservations
        WHERE RoomId = $roomId
          AND Id <> $ignoredReservationId
          AND Status IN ('Pending', 'Confirmed', 'Reserved', 'Checked In')
          AND (Status <> 'Pending' OR ExpiresAt IS NULL OR ExpiresAt > $now)
          AND date(CheckInDate) < date($checkOutDate)
          AND date(CheckOutDate) > date($checkInDate);
        """;

    private static void AddOverlapParameters(
        AppDbCommand command,
        int roomId,
        DateTime checkInDate,
        DateTime checkOutDate,
        int ignoredReservationId)
    {
        command.Parameters.AddWithValue("$roomId", roomId);
        command.Parameters.AddWithValue("$ignoredReservationId", ignoredReservationId);
        command.Parameters.AddWithValue("$checkInDate", ToDateText(checkInDate));
        command.Parameters.AddWithValue("$checkOutDate", ToDateText(checkOutDate));
        command.Parameters.AddWithValue("$now", UtcText(DateTime.UtcNow));
    }

    private static ExistingState? GetExistingState(
        AppDbConnection connection,
        AppDbTransaction? transaction,
        int reservationId,
        bool lockRow)
    {
        using AppDbCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            "SELECT RoomId, Status, Version, IFNULL(StatusChangedAt, '') FROM Reservations WHERE Id = $id" +
            (lockRow && connection.Provider == DatabaseProviderKind.MySql ? " FOR UPDATE;" : ";");
        command.Parameters.AddWithValue("$id", reservationId);
        using AppDbDataReader reader = command.ExecuteReader();
        return reader.Read()
            ? new ExistingState(reader.GetInt32(0), reader.GetString(1), reader.GetInt32(2), reader.GetString(3))
            : null;
    }

    private static StatusSnapshot? GetStatusSnapshot(
        AppDbConnection connection,
        AppDbTransaction transaction,
        int reservationId,
        bool lockRow)
    {
        using AppDbCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            SELECT res.Id, res.RoomId, res.Status, res.Version,
                   res.CheckInDate, res.CheckOutDate,
                   trim(COALESCE(NULLIF(g.FirstName, ''), '') || ' ' || COALESCE(NULLIF(g.LastName, ''), '')),
                   IFNULL(g.Email, '')
            FROM Reservations res
            INNER JOIN Guests g ON g.Id = res.GuestId
            WHERE res.Id = $id
            """ + (lockRow && connection.Provider == DatabaseProviderKind.MySql ? " FOR UPDATE;" : ";");
        command.Parameters.AddWithValue("$id", reservationId);
        using AppDbDataReader reader = command.ExecuteReader();
        return reader.Read()
            ? new StatusSnapshot(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetString(2),
                reader.GetInt32(3),
                DateTime.Parse(reader.GetString(4)),
                DateTime.Parse(reader.GetString(5)),
                new GuestContact(reader.GetString(6).Trim(), reader.GetString(7)))
            : null;
    }

    private static void AcquireRoomLock(
        AppDbConnection connection,
        AppDbTransaction transaction,
        int roomId)
    {
        using AppDbCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = connection.Provider == DatabaseProviderKind.MySql
            ? "SELECT Id FROM Rooms WHERE Id = $roomId FOR UPDATE;"
            : "UPDATE Rooms SET Id = Id WHERE Id = $roomId;";
        command.Parameters.AddWithValue("$roomId", roomId);
        object? result = connection.Provider == DatabaseProviderKind.MySql
            ? command.ExecuteScalar()
            : command.ExecuteNonQuery();
        if (Convert.ToInt32(result ?? 0) <= 0)
            throw new InvalidOperationException("The selected room no longer exists.");
    }

    private static GuestContact GetGuestContact(
        AppDbConnection connection,
        AppDbTransaction transaction,
        int guestId)
    {
        using AppDbCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            SELECT trim(COALESCE(NULLIF(g.FirstName, ''), '') || ' ' || COALESCE(NULLIF(g.LastName, ''), '')),
                   IFNULL(g.Email, '')
            FROM Guests g WHERE g.Id = $guestId;
            """;
        command.Parameters.AddWithValue("$guestId", guestId);
        using AppDbDataReader reader = command.ExecuteReader();
        if (!reader.Read()) throw new InvalidOperationException("The selected guest no longer exists.");
        return new GuestContact(reader.GetString(0).Trim(), reader.GetString(1));
    }

    private static string GetRoomNumber(
        AppDbConnection connection,
        AppDbTransaction transaction,
        int roomId)
    {
        using AppDbCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT RoomNumber FROM Rooms WHERE Id = $roomId;";
        command.Parameters.AddWithValue("$roomId", roomId);
        return Convert.ToString(command.ExecuteScalar()) ?? roomId.ToString();
    }

    private static void QueueAdminNotification(
        AppDbConnection connection,
        AppDbTransaction transaction,
        string type,
        string title,
        string message,
        int reservationId,
        string nowText)
    {
        using AppDbCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            INSERT INTO Notifications (
                RecipientUserId, Type, Title, Message, EntityType, EntityId, IsRead, CreatedAt, ReadAt)
            VALUES (NULL, $type, $title, $message, 'Reservation', $entityId, 0, $createdAt, NULL);
            """;
        command.Parameters.AddWithValue("$type", type);
        command.Parameters.AddWithValue("$title", InputSanitizer.SingleLine(title, 200));
        command.Parameters.AddWithValue("$message", InputSanitizer.MultiLine(message, 1000));
        command.Parameters.AddWithValue("$entityId", reservationId);
        command.Parameters.AddWithValue("$createdAt", nowText);
        command.ExecuteNonQuery();
    }

    private static void QueueGuestStatusNotification(
        AppDbConnection connection,
        AppDbTransaction transaction,
        int reservationId,
        int version,
        GuestContact guest,
        string status,
        DateTime checkInDate,
        DateTime checkOutDate,
        string nowText)
    {
        string email = InputSanitizer.Email(guest.Email);
        if (string.IsNullOrWhiteSpace(email)) return;

        string subject = $"Reservation #{reservationId}: {status}";
        string body =
            $"Hello {guest.Name},\n\n" +
            $"Your reservation status is now: {status}.\n" +
            $"Stay: {checkInDate:MMM dd, yyyy} to {checkOutDate:MMM dd, yyyy}.\n\n" +
            "Please contact the resort if you need assistance.";
        string dedupe = $"Reservation:{reservationId}:Status:{status}:Version:{version}";

        using AppDbCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            INSERT OR IGNORE INTO NotificationOutbox (
                EventType, ReservationId, RecipientEmail, Subject, Body,
                Status, AttemptCount, NextAttemptAt, CreatedAt, SentAt, LastError, DeduplicationKey)
            VALUES (
                'ReservationStatusChanged', $reservationId, $recipientEmail, $subject, $body,
                'Pending', 0, $nextAttemptAt, $createdAt, NULL, '', $deduplicationKey);
            """;
        command.Parameters.AddWithValue("$reservationId", reservationId);
        command.Parameters.AddWithValue("$recipientEmail", email);
        command.Parameters.AddWithValue("$subject", subject);
        command.Parameters.AddWithValue("$body", body);
        command.Parameters.AddWithValue("$nextAttemptAt", nowText);
        command.Parameters.AddWithValue("$createdAt", nowText);
        command.Parameters.AddWithValue("$deduplicationKey", dedupe);
        command.ExecuteNonQuery();
    }

    private static bool IsTransitionAllowed(string current, string next)
    {
        if (string.Equals(current, next, StringComparison.OrdinalIgnoreCase)) return false;
        return current switch
        {
            "Pending" => next is "Confirmed" or "Cancelled" or "Expired",
            "Confirmed" => next is "Checked In" or "Cancelled",
            "Reserved" => next is "Checked In" or "Cancelled",
            "Checked In" => next == "Checked Out",
            _ => false
        };
    }

    private static void AddReservationParameters(
        AppDbCommand command,
        Reservation reservation,
        string status)
    {
        command.Parameters.AddWithValue("$guestId", reservation.GuestId);
        command.Parameters.AddWithValue("$roomId", reservation.RoomId);
        command.Parameters.AddWithValue("$checkInDate", ToDateText(reservation.CheckInDate));
        command.Parameters.AddWithValue("$checkOutDate", ToDateText(reservation.CheckOutDate));
        command.Parameters.AddWithValue("$checkInTime", NormalizeTime(reservation.CheckInTime, "14:00"));
        command.Parameters.AddWithValue("$checkOutTime", NormalizeTime(reservation.CheckOutTime, "12:00"));
        command.Parameters.AddWithValue("$nights", reservation.Nights);
        command.Parameters.AddWithValue("$totalAmount", reservation.TotalAmount);
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$notes", InputSanitizer.MultiLine(reservation.Notes, 1000));
    }

    private static void UpdateRoomStatus(
        AppDbConnection connection,
        AppDbTransaction transaction,
        int roomId,
        string reservationStatus)
    {
        if (reservationStatus == "Checked In")
        {
            SetRoomStatus(connection, transaction, roomId, "Occupied");
            return;
        }

        if (reservationStatus is "Checked Out" or "Cancelled" or "Expired" or "Confirmed" or "Reserved" or "Pending")
            SetRoomAvailableIfNoActiveReservations(connection, transaction, roomId);
    }

    private static void SetRoomAvailableIfNoActiveReservations(
        AppDbConnection connection,
        AppDbTransaction transaction,
        int roomId)
    {
        using AppDbCommand countCommand = connection.CreateCommand();
        countCommand.Transaction = transaction;
        countCommand.CommandText =
            """
            SELECT COUNT(*) FROM Reservations
            WHERE RoomId = $roomId AND Status = 'Checked In';
            """;
        countCommand.Parameters.AddWithValue("$roomId", roomId);
        if (Convert.ToInt64(countCommand.ExecuteScalar() ?? 0L) == 0)
            SetRoomStatus(connection, transaction, roomId, "Available");
    }

    private static void SetRoomStatus(
        AppDbConnection connection,
        AppDbTransaction transaction,
        int roomId,
        string status)
    {
        using AppDbCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            UPDATE Rooms SET Status = $status
            WHERE Id = $roomId AND Status NOT IN ('Maintenance', 'Cleaning');
            """;
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$roomId", roomId);
        command.ExecuteNonQuery();
    }

    private static string NormalizeStatus(string? value)
    {
        string status = InputSanitizer.SingleLine(value, 40);
        return string.IsNullOrWhiteSpace(status) ? "Pending" : status;
    }

    private static string NormalizeTime(string value, string fallback)
        => TimeOnly.TryParse(value, out TimeOnly time) ? time.ToString("HH:mm") : fallback;

    private static string ToDateText(DateTime date) => date.ToString("yyyy-MM-dd");
    private static string UtcText(DateTime value) => value.ToString("yyyy-MM-dd HH:mm:ss");

    private static DateTime ParseUtc(string value)
        => DateTime.TryParse(value, out DateTime parsed)
            ? DateTime.SpecifyKind(parsed, DateTimeKind.Utc)
            : DateTime.UtcNow;

    private static DateTime? ParseNullableUtc(string value)
        => DateTime.TryParse(value, out DateTime parsed)
            ? DateTime.SpecifyKind(parsed, DateTimeKind.Utc)
            : null;

    private sealed record ExistingState(int RoomId, string Status, int Version, string StatusChangedAt);
    private sealed record GuestContact(string Name, string Email);
    private sealed record StatusSnapshot(
        int Id,
        int RoomId,
        string Status,
        int Version,
        DateTime CheckInDate,
        DateTime CheckOutDate,
        GuestContact Guest);
}
