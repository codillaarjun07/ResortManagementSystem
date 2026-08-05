using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ResortManagementSystem.Models;
using ResortManagementSystem.Services;

namespace ResortManagementSystem.ViewModels;

public partial class GuestsViewModel : ObservableObject
{
    private readonly GuestRepository _guestRepository = new();
    private readonly GuestHistoryRepository _guestHistoryRepository = new();
    private readonly GuestAvatarService _guestAvatarService = new();
    private List<Guest> _allGuests = [];
    private List<GuestHistoryItem> _allProfileHistory = [];
    private bool _removeProfileAvatarOnSave;

    public ObservableCollection<Guest> Guests { get; } = [];
    public ObservableCollection<GuestHistoryItem> ProfileHistory { get; } = [];
    public ObservableCollection<string> PriorityOptions { get; } =
        ["Standard", "Senior Citizen", "PWD", "Pregnant", "VIP", "Needs Assistance"];
    public ObservableCollection<string> ProfileHistoryStatusFilters { get; } = ["All"];

    [ObservableProperty] private string searchText = string.Empty;
    [ObservableProperty] private Guest? selectedGuest;
    [ObservableProperty] private bool isGuestFormOpen;
    [ObservableProperty] private bool isDeleteConfirmationOpen;
    [ObservableProperty] private bool isEditing;
    [ObservableProperty] private string formTitle = "Add Guest";
    [ObservableProperty] private string firstName = string.Empty;
    [ObservableProperty] private string lastName = string.Empty;
    [ObservableProperty] private string phoneNumber = string.Empty;
    [ObservableProperty] private string email = string.Empty;
    [ObservableProperty] private string address = string.Empty;
    [ObservableProperty] private string idType = string.Empty;
    [ObservableProperty] private string idNumber = string.Empty;
    [ObservableProperty] private string notes = string.Empty;
    [ObservableProperty] private string priorityStatus = "Standard";
    [ObservableProperty] private string errorMessage = string.Empty;

    [ObservableProperty] private bool isGuestProfileOpen;
    [ObservableProperty] private Guest? profileGuest;
    [ObservableProperty] private string profileAvatarPreviewPath = string.Empty;
    [ObservableProperty] private bool hasProfileAvatar;
    [ObservableProperty] private string pendingProfileAvatarSourcePath = string.Empty;
    [ObservableProperty] private string profileMessage = string.Empty;
    [ObservableProperty] private string profileHistorySearchText = string.Empty;
    [ObservableProperty] private string selectedProfileHistoryStatus = "All";

    public string ProfileFullName => ProfileGuest?.FullName ?? "Guest Profile";
    public string ProfileInitials => ProfileGuest?.Initials ?? "G";
    public string ProfilePhone => EmptyFallback(ProfileGuest?.PhoneNumber, "No phone number");
    public string ProfileEmail => EmptyFallback(ProfileGuest?.Email, "No email address");
    public string ProfileAddress => EmptyFallback(ProfileGuest?.Address, "No address recorded");
    public string ProfileIdentification => BuildProfileIdentification(ProfileGuest);
    public string ProfileNotes => EmptyFallback(ProfileGuest?.Notes, "No guest notes recorded.");
    public string ProfilePriority => EmptyFallback(ProfileGuest?.PriorityStatus, "Standard");

    public GuestsViewModel()
    {
        LoadGuests();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilters();
    partial void OnProfileHistorySearchTextChanged(string value) => ApplyProfileHistoryFilters();
    partial void OnSelectedProfileHistoryStatusChanged(string value) => ApplyProfileHistoryFilters();

    partial void OnProfileAvatarPreviewPathChanged(string value)
    {
        HasProfileAvatar = !string.IsNullOrWhiteSpace(value);
    }

    partial void OnProfileGuestChanged(Guest? value)
    {
        OnPropertyChanged(nameof(ProfileFullName));
        OnPropertyChanged(nameof(ProfileInitials));
        OnPropertyChanged(nameof(ProfilePhone));
        OnPropertyChanged(nameof(ProfileEmail));
        OnPropertyChanged(nameof(ProfileAddress));
        OnPropertyChanged(nameof(ProfileIdentification));
        OnPropertyChanged(nameof(ProfileNotes));
        OnPropertyChanged(nameof(ProfilePriority));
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
    private void EditGuest(Guest? guest)
    {
        if (guest is null)
        {
            return;
        }

        SelectedGuest = guest;
        FirstName = guest.FirstName;
        LastName = guest.LastName;
        PhoneNumber = guest.PhoneNumber;
        Email = guest.Email;
        Address = guest.Address;
        IdType = guest.IdType;
        IdNumber = guest.IdNumber;
        Notes = guest.Notes;
        PriorityStatus = string.IsNullOrWhiteSpace(guest.PriorityStatus)
            ? "Standard"
            : guest.PriorityStatus;
        ErrorMessage = string.Empty;
        IsEditing = true;
        FormTitle = "Edit Guest";
        IsGuestProfileOpen = false;
        IsGuestFormOpen = true;
    }

    [RelayCommand]
    private void OpenProfile(Guest? guest)
    {
        if (guest is null)
        {
            return;
        }

        ProfileGuest = guest;
        ProfileAvatarPreviewPath = guest.AvatarPath;
        PendingProfileAvatarSourcePath = string.Empty;
        _removeProfileAvatarOnSave = false;
        ProfileMessage = string.Empty;
        ProfileHistorySearchText = string.Empty;
        SelectedProfileHistoryStatus = "All";
        LoadProfileHistory(guest.Id);
        IsGuestProfileOpen = true;
    }

    [RelayCommand]
    private void CloseProfile()
    {
        IsGuestProfileOpen = false;
        ProfileGuest = null;
        ProfileHistory.Clear();
        ProfileMessage = string.Empty;
        PendingProfileAvatarSourcePath = string.Empty;
        _removeProfileAvatarOnSave = false;
    }

    [RelayCommand]
    private void EditProfileGuest()
    {
        EditGuest(ProfileGuest);
    }

    [RelayCommand]
    private void RemoveProfilePhoto()
    {
        if (ProfileGuest is null)
        {
            return;
        }

        ProfileAvatarPreviewPath = string.Empty;
        PendingProfileAvatarSourcePath = string.Empty;
        _removeProfileAvatarOnSave = true;
        ProfileMessage = "Photo will be removed after you click Save Photo.";
    }

    [RelayCommand]
    private void SaveProfilePhoto()
    {
        if (ProfileGuest is null)
        {
            return;
        }

        try
        {
            if (_removeProfileAvatarOnSave)
            {
                _guestAvatarService.DeleteManagedAvatar(ProfileGuest.AvatarPath);
                ProfileGuest.AvatarPath = string.Empty;
            }
            else if (!string.IsNullOrWhiteSpace(PendingProfileAvatarSourcePath))
            {
                ProfileGuest.AvatarPath = _guestAvatarService.SaveAvatar(
                    PendingProfileAvatarSourcePath,
                    ProfileGuest.Id,
                    ProfileGuest.AvatarPath);
            }
            else
            {
                ProfileMessage = "Choose a new photo first.";
                return;
            }

            _guestRepository.UpdateGuest(ProfileGuest);
            int guestId = ProfileGuest.Id;
            LoadGuests();
            ProfileGuest = _allGuests.FirstOrDefault(guest => guest.Id == guestId);
            ProfileAvatarPreviewPath = ProfileGuest?.AvatarPath ?? string.Empty;
            PendingProfileAvatarSourcePath = string.Empty;
            _removeProfileAvatarOnSave = false;
            ProfileMessage = "Guest photo saved.";
        }
        catch (Exception ex)
        {
            ProfileMessage = "Could not save photo: " + ex.Message;
        }
    }

    public void SetProfilePhotoPreview(string imagePath)
    {
        if (ProfileGuest is null)
        {
            return;
        }

        if (!GuestAvatarService.IsSupportedImage(imagePath))
        {
            ProfileMessage = "Select a JPG, JPEG, PNG, WEBP, or BMP image.";
            return;
        }

        PendingProfileAvatarSourcePath = imagePath;
        ProfileAvatarPreviewPath = imagePath;
        _removeProfileAvatarOnSave = false;
        ProfileMessage = "Photo selected. Click Save Photo to confirm.";
    }

    [RelayCommand]
    private void DeleteGuest(Guest? guest)
    {
        if (guest is null)
        {
            return;
        }

        SelectedGuest = guest;
        IsDeleteConfirmationOpen = true;
    }

    [RelayCommand]
    private void ConfirmDelete()
    {
        if (SelectedGuest is null)
        {
            return;
        }

        _guestRepository.DeleteGuest(SelectedGuest.Id);
        _guestAvatarService.DeleteManagedAvatar(SelectedGuest.AvatarPath);
        IsDeleteConfirmationOpen = false;
        SelectedGuest = null;
        LoadGuests();
    }

    [RelayCommand]
    private void Save()
    {
        ErrorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(FirstName))
        {
            ErrorMessage = "First name is required.";
            return;
        }

        if (string.IsNullOrWhiteSpace(LastName))
        {
            ErrorMessage = "Last name is required.";
            return;
        }

        if (string.IsNullOrWhiteSpace(PhoneNumber))
        {
            ErrorMessage = "Phone number is required.";
            return;
        }

        if (!string.IsNullOrWhiteSpace(Email) && !IsValidEmail(Email))
        {
            ErrorMessage = "Email must be valid.";
            return;
        }

        Guest guest = new()
        {
            Id = SelectedGuest?.Id ?? 0,
            FirstName = FirstName.Trim(),
            LastName = LastName.Trim(),
            PhoneNumber = PhoneNumber.Trim(),
            Email = Email.Trim(),
            Address = Address.Trim(),
            IdType = IdType.Trim(),
            IdNumber = IdNumber.Trim(),
            Notes = Notes.Trim(),
            AvatarPath = SelectedGuest?.AvatarPath ?? string.Empty,
            PriorityStatus = string.IsNullOrWhiteSpace(PriorityStatus)
                ? "Standard"
                : PriorityStatus.Trim()
        };

        if (IsEditing)
        {
            _guestRepository.UpdateGuest(guest);
        }
        else
        {
            _guestRepository.AddGuest(guest);
        }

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

    private void LoadGuests()
    {
        _allGuests = _guestRepository.GetAllGuest();
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        string search = SearchText.Trim();
        IEnumerable<Guest> filteredGuests = _allGuests;

        if (!string.IsNullOrWhiteSpace(search))
        {
            filteredGuests = filteredGuests.Where(guest =>
                guest.FirstName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                guest.LastName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                guest.PhoneNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                guest.Email.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                guest.PriorityStatus.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        Guests.Clear();
        foreach (Guest guest in filteredGuests)
        {
            Guests.Add(guest);
        }
    }

    private void LoadProfileHistory(int guestId)
    {
        try
        {
            _allProfileHistory = _guestHistoryRepository.GetGuestHistory(guestId);
            RebuildProfileHistoryStatusFilters();
            ApplyProfileHistoryFilters();
        }
        catch (Exception ex)
        {
            _allProfileHistory = [];
            ProfileHistory.Clear();
            ProfileMessage = "Could not load transaction history: " + ex.Message;
        }
    }

    private void RebuildProfileHistoryStatusFilters()
    {
        string current = SelectedProfileHistoryStatus;
        ProfileHistoryStatusFilters.Clear();
        ProfileHistoryStatusFilters.Add("All");

        foreach (string status in _allProfileHistory
                     .Select(item => item.Status)
                     .Where(status => !string.IsNullOrWhiteSpace(status))
                     .Distinct(StringComparer.OrdinalIgnoreCase)
                     .OrderBy(status => status))
        {
            ProfileHistoryStatusFilters.Add(status);
        }

        SelectedProfileHistoryStatus = ProfileHistoryStatusFilters.Contains(current)
            ? current
            : "All";
    }

    private void ApplyProfileHistoryFilters()
    {
        string search = ProfileHistorySearchText.Trim();
        IEnumerable<GuestHistoryItem> filtered = _allProfileHistory;

        if (!string.IsNullOrWhiteSpace(search))
        {
            filtered = filtered.Where(item =>
                item.TransactionNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.Type.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.Service.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.Status.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.Notes.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.Equals(SelectedProfileHistoryStatus, "All", StringComparison.OrdinalIgnoreCase))
        {
            filtered = filtered.Where(item =>
                item.Status.Equals(SelectedProfileHistoryStatus, StringComparison.OrdinalIgnoreCase));
        }

        ProfileHistory.Clear();
        foreach (GuestHistoryItem item in filtered)
        {
            ProfileHistory.Add(item);
        }
    }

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
        Notes = string.Empty;
        PriorityStatus = "Standard";
        ErrorMessage = string.Empty;
    }


    private static string BuildProfileIdentification(Guest? guest)
    {
        if (guest is null)
        {
            return "No identification recorded";
        }

        string value = string.Join(
            " - ",
            new[] { guest.IdType, guest.IdNumber }
                .Where(item => !string.IsNullOrWhiteSpace(item)));

        return string.IsNullOrWhiteSpace(value)
            ? "No identification recorded"
            : value;
    }

    private static string EmptyFallback(string? value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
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
