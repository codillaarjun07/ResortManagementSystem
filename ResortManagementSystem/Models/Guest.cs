using System.IO;

namespace ResortManagementSystem.Models;

public class Guest
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}".Trim();
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string IdType { get; set; } = string.Empty;
    public string IdNumber { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public string AvatarPath { get; set; } = string.Empty;
    public string PriorityStatus { get; set; } = "Standard";

    public bool HasAvatar => !string.IsNullOrWhiteSpace(AvatarPath) && File.Exists(AvatarPath);

    public string Initials
    {
        get
        {
            string[] parts = FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length switch
            {
                0 => "G",
                1 => parts[0][0].ToString().ToUpperInvariant(),
                _ => string.Concat(parts[0][0], parts[^1][0]).ToUpperInvariant()
            };
        }
    }

    public string PriorityDisplay => string.IsNullOrWhiteSpace(PriorityStatus)
        ? "Standard"
        : PriorityStatus;
}
