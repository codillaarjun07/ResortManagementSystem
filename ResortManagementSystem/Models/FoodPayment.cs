namespace ResortManagementSystem.Models;

public class FoodPayment
{
    public int Id { get; set; }
    public int FoodOrderId { get; set; }
    public string GuestName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; } = DateTime.Today;
    public string PaymentMethod { get; set; } = "Cash";
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
}
