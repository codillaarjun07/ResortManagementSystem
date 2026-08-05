namespace ResortManagementSystem.Models;

public sealed record ReservationSaveResult(
    bool Success,
    string Message,
    int ReservationId = 0,
    int Version = 0)
{
    public static ReservationSaveResult Ok(int reservationId, int version, string message = "Reservation saved.")
        => new(true, message, reservationId, version);

    public static ReservationSaveResult Fail(string message)
        => new(false, message);
}
