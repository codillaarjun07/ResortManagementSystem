namespace ResortManagementSystem.Models;

public class Room
{
    public int Id { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomType { get; set; } = string.Empty;
    public string DisplayName => $"{RoomNumber} - {RoomType}";
    public decimal PricePerNight { get; set; }
    public int Capacity { get; set; }
    public string Status { get; set; } = "Available";
    public string EffectiveStatus { get; set; } = "Available";
    public string Description { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;
    public string Amenities { get; set; } = string.Empty;
    public string BedType { get; set; } = string.Empty;
    public decimal Rating { get; set; }

    public int? ActiveReservationId { get; set; }
    public int? ActiveGuestId { get; set; }
    public string ActiveReservationStatus { get; set; } = string.Empty;
    public string ActiveGuestName { get; set; } = string.Empty;
    public string ActiveGuestContact { get; set; } = string.Empty;
    public string ActiveGuestEmail { get; set; } = string.Empty;
    public DateTime? ActiveCheckInDate { get; set; }
    public DateTime? ActiveCheckOutDate { get; set; }
    public string ActiveCheckInTime { get; set; } = "14:00";
    public string ActiveCheckOutTime { get; set; } = "12:00";
    public int ActiveStayNights { get; set; }

    public bool HasImage => !string.IsNullOrWhiteSpace(ImagePath);
    public bool HasActiveGuest => ActiveGuestId.HasValue && !string.IsNullOrWhiteSpace(ActiveGuestName);
    // ROOM_CLICK_OCCUPANCY_PATCH_V1
    public bool HasCurrentOccupant =>
        ActiveReservationStatus.Equals("Checked In", StringComparison.OrdinalIgnoreCase) &&
        HasActiveGuest;
    public bool HasUpcomingReservation =>
        ActiveReservationStatus.Equals("Reserved", StringComparison.OrdinalIgnoreCase) &&
        HasActiveGuest;
    public string OccupancyStateTitle => HasCurrentOccupant
        ? "CURRENT OCCUPANT"
        : HasUpcomingReservation
            ? "UPCOMING RESERVATION"
            : "ROOM OCCUPANCY";
    public string OccupancyStateMessage => HasCurrentOccupant
        ? "This guest is currently checked in to the room."
        : HasUpcomingReservation
            ? "No guest is currently inside. This reservation is scheduled next."
            : EffectiveStatus is "Maintenance" or "Cleaning"
                ? $"This room is currently marked {EffectiveStatus.ToLowerInvariant()}."
                : "No guest is currently checked in to this room.";
    public string OccupancyGuestName => HasActiveGuest
        ? ActiveGuestName
        : "No active guest";
    public string OccupancyContactText => HasActiveGuest && !string.IsNullOrWhiteSpace(ActiveGuestContact)
        ? ActiveGuestContact
        : "No contact number";
    public string OccupancyEmailText => HasActiveGuest && !string.IsNullOrWhiteSpace(ActiveGuestEmail)
        ? ActiveGuestEmail
        : "No email address";
    public string CheckInLabel => HasCurrentOccupant ? "CHECKED IN" : "CHECK-IN";
    public string CheckOutLabel => HasCurrentOccupant ? "EXPECTED CHECK-OUT" : "CHECK-OUT";
    public string OccupancyStayDurationText => HasActiveGuest ? StayDurationText : "No active stay";
    public bool IsOccupied => EffectiveStatus.Equals("Occupied", StringComparison.OrdinalIgnoreCase);
    public bool IsReserved => EffectiveStatus.Equals("Reserved", StringComparison.OrdinalIgnoreCase);
    public string PriceDisplay => $"P{PricePerNight:N2}";
    public string CapacityDisplay => $"{Capacity} guest{(Capacity == 1 ? string.Empty : "s")}";
    public string RatingDisplay => Rating > 0 ? $"{Rating:N1} / 5" : "Not rated";
    public string StayDurationText => ActiveStayNights <= 0
        ? "Same-day stay"
        : $"{ActiveStayNights} night{(ActiveStayNights == 1 ? string.Empty : "s")}";
    public string ActiveCheckInDisplay => FormatTimestamp(ActiveCheckInDate, ActiveCheckInTime);
    public string ActiveCheckOutDisplay => FormatTimestamp(ActiveCheckOutDate, ActiveCheckOutTime);
    public string GuestPanelLabel => IsOccupied ? "ACTIVE GUEST" : "UPCOMING RESERVATION";
    public string GuestInitials
    {
        get
        {
            string[] parts = ActiveGuestName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length switch
            {
                0 => "G",
                1 => parts[0][0].ToString().ToUpperInvariant(),
                _ => string.Concat(parts[0][0], parts[^1][0]).ToUpperInvariant()
            };
        }
    }

    private static string FormatTimestamp(DateTime? date, string time)
    {
        if (date is null)
        {
            return "Not scheduled";
        }

        if (TimeOnly.TryParse(time, out TimeOnly parsedTime))
        {
            return $"{date:MMM dd, yyyy} · {parsedTime:h:mm tt}";
        }

        return date.Value.ToString("MMM dd, yyyy");
    }
}
