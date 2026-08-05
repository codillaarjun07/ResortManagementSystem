namespace ResortManagementSystem.Models;

public class RentalAsset
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string AssetType { get; set; } = "Cottage";
    public string RateType { get; set; } = "Daily";
    public decimal RateAmount { get; set; }
    public int Capacity { get; set; } = 1;
    public string Status { get; set; } = "Available";
    public string EffectiveStatus { get; set; } = "Available";
    public string Description { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;
    public string Amenities { get; set; } = string.Empty;
    public string RentalRules { get; set; } = string.Empty;
    public int MinimumUnits { get; set; } = 1;
    public bool IsActive { get; set; } = true;

    public int? ActiveBookingId { get; set; }
    public int? ActiveGuestId { get; set; }
    public string ActiveBookingStatus { get; set; } = string.Empty;
    public string ActiveGuestName { get; set; } = string.Empty;
    public string ActiveGuestContact { get; set; } = string.Empty;
    public string ActiveGuestEmail { get; set; } = string.Empty;
    public DateTime? ActiveStartAt { get; set; }
    public DateTime? ActiveEndAt { get; set; }
    public decimal ActiveTotalAmount { get; set; }

    public bool HasImage => !string.IsNullOrWhiteSpace(ImagePath);
    public bool HasActiveBooking => ActiveBookingId.HasValue;
    public bool IsOccupied => EffectiveStatus.Equals("Occupied", StringComparison.OrdinalIgnoreCase);
    public bool IsReserved => EffectiveStatus.Equals("Reserved", StringComparison.OrdinalIgnoreCase);
    public bool IsMaintenance => EffectiveStatus.Equals("Maintenance", StringComparison.OrdinalIgnoreCase);
    public bool CanCheckIn => IsReserved;
    public bool CanCheckOut => IsOccupied;
    public bool CanCreateBooking => !IsMaintenance;
    public string DisplayName => $"{Name} · {AssetType}";
    public string RateDisplay => $"P{RateAmount:N2}";
    public string RateSuffix => RateType.Equals("Hourly", StringComparison.OrdinalIgnoreCase)
        ? "per hour"
        : "per day";
    public string CapacityDisplay => $"{Capacity} guest{(Capacity == 1 ? string.Empty : "s")}";
    public string MinimumRentalDisplay => $"Minimum {MinimumUnits} {(RateType.Equals("Hourly", StringComparison.OrdinalIgnoreCase) ? "hour" : "day")}{(MinimumUnits == 1 ? string.Empty : "s")}";
    public string ActiveWindowDisplay => ActiveStartAt.HasValue && ActiveEndAt.HasValue
        ? $"{ActiveStartAt:MMM dd, yyyy h:mm tt} – {ActiveEndAt:MMM dd, yyyy h:mm tt}"
        : "No active rental window";
    public string ActiveGuestDisplay => string.IsNullOrWhiteSpace(ActiveGuestName)
        ? "No guest assigned"
        : ActiveGuestName;
    public string ActiveBookingMessage => IsOccupied
        ? "This amenity is currently occupied."
        : IsReserved
            ? "A guest has reserved this amenity."
            : IsMaintenance
                ? "This amenity is unavailable while maintenance is in progress."
                : "This amenity is available for a new booking.";
}
