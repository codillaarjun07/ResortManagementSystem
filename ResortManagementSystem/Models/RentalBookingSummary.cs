namespace ResortManagementSystem.Models;

public sealed class RentalBookingSummary
{
    public int Id { get; set; }
    public int RentalAssetId { get; set; }
    public int GuestId { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public int Units { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public string AssetName { get; set; } = string.Empty;
    public string AssetType { get; set; } = string.Empty;
    public string RateType { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string GuestPhoneNumber { get; set; } = string.Empty;
    public string GuestEmail { get; set; } = string.Empty;

    public string AssetDisplay => string.IsNullOrWhiteSpace(AssetType)
        ? AssetName
        : string.Format("{0} · {1}", AssetName, AssetType);
    public string GuestInitials
    {
        get
        {
            string[] parts = GuestName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "G";
            if (parts.Length == 1) return parts[0][0].ToString().ToUpperInvariant();
            return string.Concat(parts[0][0], parts[^1][0]).ToUpperInvariant();
        }
    }
    public string WindowDisplay => string.Format(
        "{0:MMM dd, yyyy h:mm tt} – {1:MMM dd, yyyy h:mm tt}",
        StartAt,
        EndAt);
    public string DurationDisplay
    {
        get
        {
            TimeSpan duration = EndAt - StartAt;
            return RateType.Equals("Hourly", StringComparison.OrdinalIgnoreCase)
                ? string.Format("{0} hour(s)", Math.Max(1, (int)Math.Ceiling(duration.TotalHours)))
                : string.Format("{0} day(s)", Math.Max(1, (int)Math.Ceiling(duration.TotalDays)));
        }
    }
    public string TotalDisplay => string.Format("P{0:N2}", TotalAmount);
    public bool CanCheckIn => Status.Equals("Reserved", StringComparison.OrdinalIgnoreCase);
    public bool CanComplete => Status.Equals("Occupied", StringComparison.OrdinalIgnoreCase);
    public bool CanCancel => Status.Equals("Reserved", StringComparison.OrdinalIgnoreCase);
}
