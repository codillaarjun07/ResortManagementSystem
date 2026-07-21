namespace ResortManagementSystem.Models;

public class FoodOrder
{
    public int Id { get; set; }
    public int GuestId { get; set; }
    public string GuestName { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; } = DateTime.Today;
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "Pending";
    public string PaymentStatus { get; set; } = "Unpaid";
    public string Notes { get; set; } = string.Empty;
    public string PackagesOrdered { get; set; } = string.Empty;

    public string OrderDateDisplay => OrderDate.ToString("MMM dd, yyyy");
    public string TotalAmountDisplay => $"P{TotalAmount:N2}";
}
