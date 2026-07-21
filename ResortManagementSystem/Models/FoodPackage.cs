namespace ResortManagementSystem.Models;

public class FoodPackage
{
    public int Id { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Description { get; set; } = string.Empty;
    public string IncludedItems { get; set; } = string.Empty;
    public int GoodForGuests { get; set; }
    public bool IsActive { get; set; } = true;

    public string PriceDisplay => $"P{Price:N2}";
    public string GuestCountDisplay => $"Good for {GoodForGuests} guest{(GoodForGuests == 1 ? string.Empty : "s")}";
    public string StatusDisplay => IsActive ? "Active" : "Inactive";
}
