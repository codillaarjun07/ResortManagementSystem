using System.IO;
using System.Collections;
using System.Collections.ObjectModel;
using System.Reflection;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ResortManagementSystem.Models;
using ResortManagementSystem.Services;

namespace ResortManagementSystem.ViewModels;

public partial class GuestsViewModel : ObservableObject
{
    private readonly GuestRepository _guestRepository = new();
    private readonly ReservationRepository _reservationRepository = new();
    private List<GuestDirectoryItem> _allGuestItems = [];

    public event Action<string, int>? NavigationRequested;

    public ObservableCollection<GuestDirectoryItem> Guests { get; } = [];
    public ObservableCollection<string> GuestTypeFilters { get; } = ["All", "Standard", "VIP", "Needs Assistance"];
    public ObservableCollection<string> VerificationFilters { get; } = ["All", "Verified", "Needs verification"];
    public ObservableCollection<string> CityFilters { get; } = ["All"];
    public ObservableCollection<string> GuestTypes { get; } = ["Standard", "VIP", "Needs Assistance"];
    public ObservableCollection<Reservation> ProfileRoomStays { get; } = [];
    public ObservableCollection<Payment> ProfilePayments { get; } = [];
    public ObservableCollection<GuestActivityRecord> ProfileRentalActivities { get; } = [];

    [ObservableProperty] private string searchText = string.Empty;
    [ObservableProperty] private string selectedDirectoryTab = "Guest Directory";
    [ObservableProperty] private string selectedGuestTypeFilter = "All";
    [ObservableProperty] private string selectedVerificationFilter = "All";
    [ObservableProperty] private string selectedCityFilter = "All";
    [ObservableProperty] private GuestDirectoryItem? selectedGuest;
    [ObservableProperty] private GuestDirectoryItem? profileGuest;
    [ObservableProperty] private string selectedProfileTab = "Overview";
    [ObservableProperty] private bool isGuestFormOpen;
    [ObservableProperty] private bool isDeleteConfirmationOpen;
    [ObservableProperty] private bool isGuestProfileOpen;
    [ObservableProperty] private bool isEditing;
    [ObservableProperty] private string formTitle = "Add Guest";
    [ObservableProperty] private string firstName = string.Empty;
    [ObservableProperty] private string lastName = string.Empty;
    [ObservableProperty] private string phoneNumber = string.Empty;
    [ObservableProperty] private string email = string.Empty;
    [ObservableProperty] private string address = string.Empty;
    [ObservableProperty] private string idType = string.Empty;
    [ObservableProperty] private string idNumber = string.Empty;
    [ObservableProperty] private string guestType = "Standard";
    [ObservableProperty] private string assistanceNotes = string.Empty;
    [ObservableProperty] private string profileImagePath = string.Empty;
    [ObservableProperty] private string notes = string.Empty;
    [ObservableProperty] private string errorMessage = string.Empty;
    [ObservableProperty] private string actionMessage = string.Empty;
    [ObservableProperty] private int totalGuestsCount;
    [ObservableProperty] private int currentlyStayingCount;
    [ObservableProperty] private int upcomingGuestsCount;
    [ObservableProperty] private int priorityGuestsCount;
    [ObservableProperty] private bool hasVisibleGuests;
    [ObservableProperty] private string resultCountText = "0 guests";

    public bool IsAnyModalOpen => IsGuestFormOpen || IsDeleteConfirmationOpen || IsGuestProfileOpen;
    public bool HasProfileRoomStays => ProfileRoomStays.Count > 0;
    public bool HasProfilePayments => ProfilePayments.Count > 0;
    public bool HasProfileRentalActivities => ProfileRentalActivities.Count > 0;
    public bool HasProfileImage => !string.IsNullOrWhiteSpace(ProfileImagePath) && File.Exists(ProfileImagePath);
    public string EmptyStateText => SelectedDirectoryTab switch
    {
        "Currently Staying" => "No guests are currently checked in.",
        "Guest History" => "No guest activity matches the current filters.",
        _ => "No guests match the current filters."
    };

    public GuestsViewModel()
    {
        LoadGuests();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilters();
    partial void OnSelectedGuestTypeFilterChanged(string value) => ApplyFilters();
    partial void OnSelectedVerificationFilterChanged(string value) => ApplyFilters();
    partial void OnSelectedCityFilterChanged(string value) => ApplyFilters();
    partial void OnIsGuestFormOpenChanged(bool value) => OnPropertyChanged(nameof(IsAnyModalOpen));
    partial void OnIsDeleteConfirmationOpenChanged(bool value) => OnPropertyChanged(nameof(IsAnyModalOpen));
    partial void OnIsGuestProfileOpenChanged(bool value) => OnPropertyChanged(nameof(IsAnyModalOpen));
    partial void OnProfileImagePathChanged(string value) => OnPropertyChanged(nameof(HasProfileImage));
    partial void OnAssistanceNotesChanged(string value)
    {
        if (!string.IsNullOrWhiteSpace(value) && GuestType != "Needs Assistance")
        {
            GuestType = "Needs Assistance";
        }
    }

    [RelayCommand]
    private void RefreshGuests() => LoadGuests();

    [RelayCommand]
    private void SelectDirectoryTab(string? tab)
    {
        if (string.IsNullOrWhiteSpace(tab)) return;
        SelectedDirectoryTab = tab;
        ApplyFilters();
        OnPropertyChanged(nameof(EmptyStateText));
    }

    [RelayCommand]
    private void SelectProfileTab(string? tab)
    {
        if (!string.IsNullOrWhiteSpace(tab)) SelectedProfileTab = tab;
    }

    [RelayCommand]
    private void ClearFilters()
    {
        SearchText = string.Empty;
        SelectedGuestTypeFilter = "All";
        SelectedVerificationFilter = "All";
        SelectedCityFilter = "All";
        ApplyFilters();
    }

    [RelayCommand]
    private void AddGuest()
    {
        ClearForm();
        IsEditing = false;
        FormTitle = "Add Guest";
        IsGuestFormOpen = true;
    }

    [RelayCommand]
    private void EditGuest(GuestDirectoryItem? guestItem)
    {
        if (guestItem is null) return;

        SelectedGuest = guestItem;
        FirstName = guestItem.FirstName;
        LastName = guestItem.LastName;
        PhoneNumber = guestItem.PhoneNumber;
        Email = guestItem.Email;
        Address = guestItem.Address;
        IdType = guestItem.IdType;
        IdNumber = guestItem.IdNumber;
        GuestType = guestItem.GuestType;
        AssistanceNotes = guestItem.AssistanceNotes;
        ProfileImagePath = guestItem.ProfileImagePath;
        Notes = guestItem.Notes;
        ErrorMessage = string.Empty;
        IsEditing = true;
        FormTitle = "Edit Guest";
        IsGuestFormOpen = true;
    }

    [RelayCommand]
    private void ViewProfile(GuestDirectoryItem? guestItem)
    {
        if (guestItem is null) return;
        ProfileGuest = guestItem;
        SelectedProfileTab = "Overview";
        ProfileRoomStays.Clear();
        foreach (Reservation reservation in guestItem.RoomStays.OrderByDescending(x => x.CheckInDate))
            ProfileRoomStays.Add(reservation);
        ProfilePayments.Clear();
        foreach (Payment payment in guestItem.Payments.OrderByDescending(x => x.PaymentDate))
            ProfilePayments.Add(payment);
        ProfileRentalActivities.Clear();
        foreach (GuestActivityRecord activity in guestItem.RentalActivities)
            ProfileRentalActivities.Add(activity);
        OnPropertyChanged(nameof(HasProfileRoomStays));
        OnPropertyChanged(nameof(HasProfilePayments));
        OnPropertyChanged(nameof(HasProfileRentalActivities));
        IsGuestProfileOpen = true;
    }

    [RelayCommand]
    private void CloseGuestProfile()
    {
        IsGuestProfileOpen = false;
        ProfileGuest = null;
        ProfileRoomStays.Clear();
        ProfilePayments.Clear();
        ProfileRentalActivities.Clear();
        OnPropertyChanged(nameof(HasProfileRoomStays));
        OnPropertyChanged(nameof(HasProfilePayments));
        OnPropertyChanged(nameof(HasProfileRentalActivities));
    }

    [RelayCommand]
    private void ReserveRoom(GuestDirectoryItem? guestItem)
    {
        if (guestItem is null) return;
        GuestReservationLaunchContext.Set("Room", guestItem.Id);
        ActionMessage = $"Opening room reservations for {guestItem.FullName}.";
        NavigationRequested?.Invoke("Room", guestItem.Id);
        IsGuestProfileOpen = false;
    }

    [RelayCommand]
    private void ReserveRental(GuestDirectoryItem? guestItem)
    {
        if (guestItem is null) return;
        GuestReservationLaunchContext.Set("Rental", guestItem.Id);
        ActionMessage = $"Opening rental reservations for {guestItem.FullName}.";
        NavigationRequested?.Invoke("Rental", guestItem.Id);
        IsGuestProfileOpen = false;
    }

    [RelayCommand]
    private void DeleteGuest(GuestDirectoryItem? guestItem)
    {
        if (guestItem is null) return;
        SelectedGuest = guestItem;
        IsDeleteConfirmationOpen = true;
    }

    [RelayCommand]
    private void ConfirmDelete()
    {
        if (SelectedGuest is null) return;
        _guestRepository.DeleteGuest(SelectedGuest.Id);
        IsDeleteConfirmationOpen = false;
        SelectedGuest = null;
        LoadGuests();
    }

    [RelayCommand]
    private void Save()
    {
        ErrorMessage = string.Empty;
        string first = FirstName.Trim();
        string last = LastName.Trim();
        string phone = PhoneNumber.Trim();
        string emailAddress = Email.Trim();

        if (string.IsNullOrWhiteSpace(first))
        {
            ErrorMessage = "First name is required.";
            return;
        }
        if (string.IsNullOrWhiteSpace(last))
        {
            ErrorMessage = "Last name is required.";
            return;
        }
        if (string.IsNullOrWhiteSpace(phone))
        {
            ErrorMessage = "Phone number is required.";
            return;
        }
        if (!string.IsNullOrWhiteSpace(emailAddress) && !IsValidEmail(emailAddress))
        {
            ErrorMessage = "Email must be valid.";
            return;
        }

        int currentId = SelectedGuest?.Id ?? 0;
        if (_allGuestItems.Any(item => item.Id != currentId &&
            item.PhoneNumber.Equals(phone, StringComparison.OrdinalIgnoreCase)))
        {
            ErrorMessage = "Another guest already uses this phone number.";
            return;
        }
        if (!string.IsNullOrWhiteSpace(emailAddress) && _allGuestItems.Any(item => item.Id != currentId &&
            item.Email.Equals(emailAddress, StringComparison.OrdinalIgnoreCase)))
        {
            ErrorMessage = "Another guest already uses this email address.";
            return;
        }

        Guest guest = new()
        {
            Id = currentId,
            FirstName = first,
            LastName = last,
            PhoneNumber = phone,
            Email = emailAddress,
            Address = Address.Trim(),
            IdType = IdType.Trim(),
            IdNumber = IdNumber.Trim(),
            Notes = GuestMetadata.Compose(GuestType, AssistanceNotes, ProfileImagePath, Notes)
        };

        if (IsEditing) _guestRepository.UpdateGuest(guest);
        else _guestRepository.AddGuest(guest);

        IsGuestFormOpen = false;
        LoadGuests();
    }

    [RelayCommand]
    private void Cancel()
    {
        IsGuestFormOpen = false;
        IsDeleteConfirmationOpen = false;
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private void RemoveProfileImage() => ProfileImagePath = string.Empty;

    public void SetProfileImagePath(string path) => ProfileImagePath = path;

    private void LoadGuests()
    {
        List<Guest> guests = _guestRepository.GetAllGuest();
        List<Reservation> reservations;
        try
        {
            reservations = _reservationRepository.GetAllReservations();
        }
        catch
        {
            reservations = [];
        }

        Dictionary<int, IReadOnlyList<GuestActivityRecord>> rentalsByGuest = LoadRentalActivities(guests);
        _allGuestItems = [];

        foreach (Guest guest in guests)
        {
            List<Reservation> stays = reservations.Where(item => item.GuestId == guest.Id).ToList();
            List<Payment> payments = [];
            foreach (Reservation stay in stays)
            {
                try
                {
                    payments.AddRange(_reservationRepository.GetPaymentsForReservation(stay.Id));
                }
                catch
                {
                    // Keep the guest directory available even if a payment source is unavailable.
                }
            }

            IReadOnlyList<GuestActivityRecord> rentals = rentalsByGuest.TryGetValue(guest.Id, out IReadOnlyList<GuestActivityRecord>? activities)
                ? activities
                : [];
            _allGuestItems.Add(new GuestDirectoryItem(guest, stays, payments, rentals));
        }

        LoadCityFilters();
        UpdateSummaryCounts();
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        string search = SearchText.Trim();
        IEnumerable<GuestDirectoryItem> filtered = _allGuestItems;

        filtered = SelectedDirectoryTab switch
        {
            "Currently Staying" => filtered.Where(item => item.IsCurrentlyStaying),
            "Guest History" => filtered.Where(item => item.HasHistory),
            _ => filtered
        };

        if (!string.IsNullOrWhiteSpace(search))
        {
            filtered = filtered.Where(item =>
                item.FullName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.GuestNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.PhoneNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.Email.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.Address.Contains(search, StringComparison.OrdinalIgnoreCase));
        }
        if (SelectedGuestTypeFilter != "All")
            filtered = filtered.Where(item => item.PriorityLabel == SelectedGuestTypeFilter || item.GuestType == SelectedGuestTypeFilter);
        if (SelectedVerificationFilter != "All")
            filtered = filtered.Where(item => item.VerificationStatus == SelectedVerificationFilter);
        if (SelectedCityFilter != "All")
            filtered = filtered.Where(item => item.CityLabel == SelectedCityFilter);

        List<GuestDirectoryItem> results = filtered.OrderBy(item => item.LastName).ThenBy(item => item.FirstName).ToList();
        Guests.Clear();
        foreach (GuestDirectoryItem item in results) Guests.Add(item);

        HasVisibleGuests = Guests.Count > 0;
        ResultCountText = $"{Guests.Count} guest{(Guests.Count == 1 ? string.Empty : "s")}";
        OnPropertyChanged(nameof(EmptyStateText));
    }

    private void UpdateSummaryCounts()
    {
        TotalGuestsCount = _allGuestItems.Count;
        CurrentlyStayingCount = _allGuestItems.Count(item => item.IsCurrentlyStaying);
        UpcomingGuestsCount = _allGuestItems.Count(item => item.HasUpcomingStay);
        PriorityGuestsCount = _allGuestItems.Count(item => item.IsPriority);
    }

    private void LoadCityFilters()
    {
        string current = SelectedCityFilter;
        CityFilters.Clear();
        CityFilters.Add("All");
        foreach (string city in _allGuestItems.Select(item => item.CityLabel)
                     .Where(city => !string.IsNullOrWhiteSpace(city))
                     .Distinct(StringComparer.OrdinalIgnoreCase)
                     .OrderBy(city => city))
        {
            CityFilters.Add(city);
        }
        SelectedCityFilter = CityFilters.Contains(current) ? current : "All";
    }

    private static Dictionary<int, IReadOnlyList<GuestActivityRecord>> LoadRentalActivities(IReadOnlyList<Guest> guests)
    {
        Dictionary<int, List<GuestActivityRecord>> grouped = [];
        try
        {
            Assembly assembly = typeof(GuestsViewModel).Assembly;
            Type? repositoryType = assembly.GetTypes().FirstOrDefault(type =>
                type.IsClass && !type.IsAbstract &&
                (type.Name.Contains("RentalBookingRepository", StringComparison.OrdinalIgnoreCase) ||
                 type.Name.Contains("RentalReservationRepository", StringComparison.OrdinalIgnoreCase)));
            if (repositoryType is null) return [];

            object? repository = Activator.CreateInstance(repositoryType);
            MethodInfo? getAll = repositoryType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(method => method.GetParameters().Length == 0 &&
                    method.Name.Contains("GetAll", StringComparison.OrdinalIgnoreCase) &&
                    typeof(IEnumerable).IsAssignableFrom(method.ReturnType));
            if (repository is null || getAll?.Invoke(repository, null) is not IEnumerable records) return [];

            foreach (object record in records)
            {
                int guestId = ReadInt(record, "GuestId");
                if (guestId <= 0)
                {
                    string guestName = ReadString(record, "GuestName", "CustomerName");
                    guestId = guests.FirstOrDefault(guest => guest.FullName.Equals(guestName, StringComparison.OrdinalIgnoreCase))?.Id ?? 0;
                }
                if (guestId <= 0) continue;

                GuestActivityRecord activity = new()
                {
                    Title = FirstNonEmpty(ReadString(record, "AssetName", "RentalName", "AmenityName", "Name"), "Rental booking"),
                    Subtitle = BuildRentalSubtitle(record),
                    DateText = ReadDate(record, "StartDate", "BookingDate", "RentalDate", "Date").ToString("MMM dd, yyyy"),
                    Status = FirstNonEmpty(ReadString(record, "Status"), "Recorded"),
                    AmountText = FormatMoney(ReadDecimal(record, "TotalAmount", "Amount", "Total"))
                };
                if (!grouped.TryGetValue(guestId, out List<GuestActivityRecord>? list))
                {
                    list = [];
                    grouped[guestId] = list;
                }
                list.Add(activity);
            }
        }
        catch
        {
            return [];
        }

        return grouped.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyList<GuestActivityRecord>)pair.Value.OrderByDescending(item => item.DateText).ToList());
    }

    private static string BuildRentalSubtitle(object record)
    {
        string type = ReadString(record, "AssetType", "RentalType", "Category");
        string schedule = ReadString(record, "ScheduleDisplay", "DateRangeDisplay", "DurationDisplay");
        if (!string.IsNullOrWhiteSpace(type) && !string.IsNullOrWhiteSpace(schedule)) return $"{type} · {schedule}";
        return FirstNonEmpty(type, schedule, "Rental and amenity activity");
    }

    private static string ReadString(object source, params string[] names)
    {
        foreach (string name in names)
        {
            PropertyInfo? property = source.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (property?.GetValue(source)?.ToString() is string value && !string.IsNullOrWhiteSpace(value)) return value.Trim();
        }
        return string.Empty;
    }

    private static int ReadInt(object source, params string[] names)
    {
        string value = ReadString(source, names);
        return int.TryParse(value, out int result) ? result : 0;
    }

    private static decimal ReadDecimal(object source, params string[] names)
    {
        string value = ReadString(source, names);
        return decimal.TryParse(value, out decimal result) ? result : 0m;
    }

    private static DateTime ReadDate(object source, params string[] names)
    {
        foreach (string name in names)
        {
            PropertyInfo? property = source.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            object? value = property?.GetValue(source);
            if (value is DateTime date) return date;
            if (DateTime.TryParse(value?.ToString(), out DateTime parsed)) return parsed;
        }
        return DateTime.Today;
    }

    private static string FormatMoney(decimal amount) => amount <= 0m ? string.Empty : $"P{amount:N2}";
    private static string FirstNonEmpty(params string[] values) => values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? string.Empty;

    private void ClearForm()
    {
        SelectedGuest = null;
        FirstName = string.Empty;
        LastName = string.Empty;
        PhoneNumber = string.Empty;
        Email = string.Empty;
        Address = string.Empty;
        IdType = string.Empty;
        IdNumber = string.Empty;
        GuestType = "Standard";
        AssistanceNotes = string.Empty;
        ProfileImagePath = string.Empty;
        Notes = string.Empty;
        ErrorMessage = string.Empty;
    }

    private static bool IsValidEmail(string email)
    {
        return Regex.IsMatch(
            email,
            @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
            RegexOptions.IgnoreCase,
            TimeSpan.FromMilliseconds(250));
    }
}
