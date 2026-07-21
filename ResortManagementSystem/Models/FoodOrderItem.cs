namespace ResortManagementSystem.Models;

public class FoodOrderItem
{
    public int Id { get; set; }
    public int FoodOrderId { get; set; }
    public int FoodPackageId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal { get; set; }

    public string UnitPriceDisplay => $"P{UnitPrice:N2}";
    public string SubtotalDisplay => $"P{Subtotal:N2}";
}
