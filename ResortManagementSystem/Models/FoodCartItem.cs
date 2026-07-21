namespace ResortManagementSystem.Models;

public class FoodCartItem
{
    public int Id { get; set; }
    public int FoodPackageId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal Subtotal => Quantity * UnitPrice;

    public string UnitPriceDisplay => $"P{UnitPrice:N2}";
    public string SubtotalDisplay => $"P{Subtotal:N2}";
}
