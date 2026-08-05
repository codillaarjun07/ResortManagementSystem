namespace ResortManagementSystem.Models;

public class AppNotification
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public string CreatedDisplay => CreatedAtUtc.ToLocalTime().ToString("MMM dd, h:mm tt");
}
