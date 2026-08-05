namespace ResortManagementSystem.Models;

public class GuestHistoryItem
{
    public string TransactionNumber { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Service { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;

    public string TypeAndService => string.IsNullOrWhiteSpace(Service)
        ? Type
        : $"{Type} - {Service}";

    public string TimestampDisplay => Timestamp == DateTime.MinValue
        ? "Unknown"
        : Timestamp.ToString("MMM dd, yyyy h:mm tt");

    public string AmountDisplay => Amount <= 0m ? "-" : $"P{Amount:N2}";
}
