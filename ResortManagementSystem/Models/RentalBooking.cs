namespace ResortManagementSystem.Models;

public class RentalBooking
{
    public int Id { get; set; }
    public int RentalAssetId { get; set; }
    public int GuestId { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public int Units { get; set; } = 1;
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "Reserved";
    public string Notes { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
