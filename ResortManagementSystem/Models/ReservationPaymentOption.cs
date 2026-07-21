namespace ResortManagementSystem.Models;

public class ReservationPaymentOption
{
    public int ReservationId { get; set; }
    public string GuestName { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string DisplayName => $"#{ReservationId} - {GuestName} / Room {RoomNumber}";
}
