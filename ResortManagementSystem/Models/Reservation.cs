namespace ResortManagementSystem.Models;

public class Reservation
{
    public int Id { get; set; }
    public int GuestId { get; set; }
    public int RoomId { get; set; }
    public string GuestName { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomType { get; set; } = string.Empty;
    public decimal PricePerNight { get; set; }
    public DateTime CheckInDate { get; set; } = DateTime.Today;
    public DateTime CheckOutDate { get; set; } = DateTime.Today.AddDays(1);
    public int Nights { get; set; } = 1;
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "Reserved";
    public string Notes { get; set; } = string.Empty;
}
