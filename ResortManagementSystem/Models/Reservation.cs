namespace ResortManagementSystem.Models;

public class Reservation
{
    public int Id { get; set; }
    public int GuestId { get; set; }
    public int RoomId { get; set; }
    public string GuestName { get; set; } = string.Empty;
    public string GuestPhoneNumber { get; set; } = string.Empty;
    public string GuestEmail { get; set; } = string.Empty;
    public string GuestAddress { get; set; } = string.Empty;
    public string GuestIdType { get; set; } = string.Empty;
    public string GuestIdNumber { get; set; } = string.Empty;
    public string GuestNotes { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomType { get; set; } = string.Empty;
    public decimal PricePerNight { get; set; }
    public DateTime CheckInDate { get; set; } = DateTime.Today;
    public DateTime CheckOutDate { get; set; } = DateTime.Today.AddDays(1);
    public string CheckInTime { get; set; } = "14:00";
    public string CheckOutTime { get; set; } = "12:00";
    public int Nights { get; set; } = 1;
    public decimal TotalAmount { get; set; }
    public decimal AmountPaid { get; set; }
    public string Status { get; set; } = "Pending";
    public string Notes { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime StatusChangedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAtUtc { get; set; }
    public int Version { get; set; } = 1;

    public decimal Balance => Math.Max(0m, TotalAmount - AmountPaid);
    public string PaymentStatus => AmountPaid <= 0m ? "Unpaid" : Balance <= 0.005m ? "Paid" : "Partial";
    public string VerificationStatus => string.IsNullOrWhiteSpace(GuestIdType) || string.IsNullOrWhiteSpace(GuestIdNumber)
        ? "Needs verification"
        : "Verified";
    public bool IsVerified => VerificationStatus == "Verified";
    public bool IsPending => Status == "Pending";
    public bool CanConfirm => Status == "Pending";
    public bool CanCancel => Status is "Pending" or "Confirmed" or "Reserved";
    public bool CanCheckIn => Status is "Confirmed" or "Reserved";
    public bool CanCheckOut => Status == "Checked In";
    public string TotalDisplay => $"P{TotalAmount:N2}";
    public string PaidDisplay => $"P{AmountPaid:N2}";
    public string BalanceDisplay => $"P{Balance:N2}";
    public string CheckInTimestampDisplay => FormatTimestamp(CheckInDate, CheckInTime);
    public string CheckOutTimestampDisplay => FormatTimestamp(CheckOutDate, CheckOutTime);
    public string StayDurationDisplay => $"{Nights} night{(Nights == 1 ? string.Empty : "s")}";
    public string SpecialRequestsDisplay => string.IsNullOrWhiteSpace(Notes) ? "No special requests recorded." : Notes;
    public string PreferencesDisplay => string.IsNullOrWhiteSpace(GuestNotes) ? "No guest preferences recorded." : GuestNotes;
    public string ExpiryDisplay => ExpiresAtUtc.HasValue
        ? $"Expires {ExpiresAtUtc.Value.ToLocalTime():MMM dd, h:mm tt}"
        : string.Empty;

    public string GuestInitials
    {
        get
        {
            string[] parts = GuestName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length switch
            {
                0 => "G",
                1 => parts[0][0].ToString().ToUpperInvariant(),
                _ => string.Concat(parts[0][0], parts[^1][0]).ToUpperInvariant()
            };
        }
    }

    private static string FormatTimestamp(DateTime date, string time)
    {
        return TimeOnly.TryParse(time, out TimeOnly parsedTime)
            ? $"{date:MMM dd, yyyy} · {parsedTime:h:mm tt}"
            : date.ToString("MMM dd, yyyy");
    }
}
