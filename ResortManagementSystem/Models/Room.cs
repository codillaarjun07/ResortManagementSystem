namespace ResortManagementSystem.Models;

public class Room
{
    public int Id { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomType { get; set; } = string.Empty;
    public string DisplayName => $"{RoomNumber} - {RoomType}";
    public decimal PricePerNight { get; set; }
    public int Capacity { get; set; }
    public string Status { get; set; } = "Available";
    public string Description { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;
    public string Amenities { get; set; } = string.Empty;
    public string BedType { get; set; } = string.Empty;
    public decimal Rating { get; set; }

    public bool HasImage => !string.IsNullOrWhiteSpace(ImagePath);
    public string PriceDisplay => $"P{PricePerNight:N2}";
    public string CapacityDisplay => $"{Capacity} guest{(Capacity == 1 ? string.Empty : "s")}";
    public string RatingDisplay => Rating > 0 ? $"{Rating:N1} / 5" : "Not rated";
}
