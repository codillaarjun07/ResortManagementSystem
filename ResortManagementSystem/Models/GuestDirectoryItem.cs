using System.IO;
using System.Reflection;
using ResortManagementSystem.Services;

namespace ResortManagementSystem.Models;

public sealed class GuestDirectoryItem
{
    private readonly GuestMetadataRecord _metadata;

    public GuestDirectoryItem(
        Guest guest,
        IReadOnlyList<Reservation> roomStays,
        IReadOnlyList<Payment> payments,
        IReadOnlyList<GuestActivityRecord> rentalActivities)
    {
        Guest = guest;
        RoomStays = roomStays;
        Payments = payments;
        RentalActivities = rentalActivities;
        _metadata = GuestMetadata.Parse(guest.Notes);
    }

    public Guest Guest { get; }
    public IReadOnlyList<Reservation> RoomStays { get; }
    public IReadOnlyList<Payment> Payments { get; }
    public IReadOnlyList<GuestActivityRecord> RentalActivities { get; }

    public int Id => Guest.Id;
    public string FirstName => Guest.FirstName;
    public string LastName => Guest.LastName;
    public string FullName => Guest.FullName;
    public string PhoneNumber => Guest.PhoneNumber;
    public string Email => Guest.Email;
    public string Address => Guest.Address;
    public string IdType => Guest.IdType;
    public string IdNumber => Guest.IdNumber;
    public string Notes => _metadata.Notes;
    public string AssistanceNotes => _metadata.AssistanceNotes;
    public string GuestType => ResolveGuestType();
    public string ProfileImagePath => ResolveProfileImagePath();
    public bool HasPhoto => !string.IsNullOrWhiteSpace(ProfileImagePath) && File.Exists(ProfileImagePath);
    public string GuestNumber => $"Guest #{Id:D5}";
    public string VerificationStatus => string.IsNullOrWhiteSpace(IdType) || string.IsNullOrWhiteSpace(IdNumber)
        ? "Needs verification"
        : "Verified";
    public bool IsVerified => VerificationStatus == "Verified";
    public bool HasAssistance => !string.IsNullOrWhiteSpace(AssistanceNotes) || GuestType == "Needs Assistance";
    public bool IsPriority => GuestType == "VIP" || HasAssistance;
    public string PriorityLabel => HasAssistance ? "Needs Assistance" : GuestType;
    public string Initials => BuildInitials(FullName);
    public string LocationDisplay => string.IsNullOrWhiteSpace(Address) ? "No address recorded" : Address;
    public string ContactEmailDisplay => string.IsNullOrWhiteSpace(Email) ? "No email recorded" : Email;

    public Reservation? CurrentStay => RoomStays
        .Where(stay => stay.Status.Equals("Checked In", StringComparison.OrdinalIgnoreCase))
        .OrderByDescending(stay => stay.CheckInDate)
        .FirstOrDefault();

    public Reservation? UpcomingStay => RoomStays
        .Where(stay => stay.Status.Equals("Reserved", StringComparison.OrdinalIgnoreCase) && stay.CheckInDate.Date >= DateTime.Today)
        .OrderBy(stay => stay.CheckInDate)
        .FirstOrDefault();

    public bool IsCurrentlyStaying => CurrentStay is not null;
    public bool HasUpcomingStay => UpcomingStay is not null;
    public bool HasHistory => RoomStays.Count > 0 || RentalActivities.Count > 0 || Payments.Count > 0;
    public int StayCount => RoomStays.Count(stay => !stay.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase));
    public int RentalCount => RentalActivities.Count;
    public decimal OutstandingBalance => RoomStays
        .Where(stay => !stay.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))
        .Sum(stay => stay.Balance);
    public string OutstandingBalanceDisplay => $"P{OutstandingBalance:N2}";
    public string ActivitySummary => $"{StayCount} stay{(StayCount == 1 ? string.Empty : "s")} · {RentalCount} rental{(RentalCount == 1 ? string.Empty : "s")}";
    public string CurrentRoomDisplay => CurrentStay is null ? "Not currently checked in" : $"Room {CurrentStay.RoomNumber} · {CurrentStay.RoomType}";
    public string CurrentStayWindowDisplay => CurrentStay is null
        ? "No active room stay"
        : $"{CurrentStay.CheckInTimestampDisplay} → {CurrentStay.CheckOutTimestampDisplay}";
    public string NextArrivalDisplay => UpcomingStay is null
        ? "No upcoming room reservation"
        : $"Arrives {UpcomingStay.CheckInDate:MMM dd, yyyy} · Room {UpcomingStay.RoomNumber}";
    public string LastVisitDisplay
    {
        get
        {
            Reservation? latest = RoomStays
                .Where(stay => !stay.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(stay => stay.CheckOutDate)
                .FirstOrDefault();
            return latest is null ? "No recorded visit" : $"Last visit: {latest.CheckOutDate:MMM dd, yyyy}";
        }
    }

    public string CityLabel
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Address)) return "Unspecified";
            string[] parts = Address.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return parts.Length == 0 ? Address.Trim() : parts[^1];
        }
    }

    private string ResolveGuestType()
    {
        string reflected = ReadStringProperty(Guest, "GuestType", "PriorityStatus", "Priority", "GuestCategory");
        if (!string.IsNullOrWhiteSpace(reflected))
        {
            if (reflected.Contains("assist", StringComparison.OrdinalIgnoreCase)) return "Needs Assistance";
            if (reflected.Equals("VIP", StringComparison.OrdinalIgnoreCase)) return "VIP";
        }

        return _metadata.GuestType;
    }

    private string ResolveProfileImagePath()
    {
        string reflected = ReadStringProperty(Guest, "ProfileImagePath", "PhotoPath", "ImagePath", "GuestPhotoPath");
        return !string.IsNullOrWhiteSpace(reflected) ? reflected : _metadata.ProfileImagePath;
    }

    private static string ReadStringProperty(object source, params string[] propertyNames)
    {
        Type type = source.GetType();
        foreach (string propertyName in propertyNames)
        {
            PropertyInfo? property = type.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (property?.GetValue(source) is string value && !string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }
        return string.Empty;
    }

    private static string BuildInitials(string fullName)
    {
        string[] parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "G",
            1 => parts[0][0].ToString().ToUpperInvariant(),
            _ => string.Concat(parts[0][0], parts[^1][0]).ToUpperInvariant()
        };
    }
}
