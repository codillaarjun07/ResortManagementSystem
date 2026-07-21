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
    private List<Guest> _allGuests = [];

    public ObservableCollection<Guest> Guests { get; } = [];

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private Guest? selectedGuest;

    [ObservableProperty]
    private bool isGuestFormOpen;

    [ObservableProperty]
    private bool isDeleteConfirmationOpen;

    [ObservableProperty]
    private bool isEditing;

    [ObservableProperty]
    private string formTitle = "Add Guest";

    [ObservableProperty]
    private string firstName = string.Empty;

    [ObservableProperty]
    private string lastName = string.Empty;

    [ObservableProperty]
    private string phoneNumber = string.Empty;

    [ObservableProperty]
    private string email = string.Empty;

    [ObservableProperty]
    private string address = string.Empty;

    [ObservableProperty]
    private string idType = string.Empty;

    [ObservableProperty]
    private string idNumber = string.Empty;

    [ObservableProperty]
    private string notes = string.Empty;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    public GuestsViewModel()
    {
        LoadGuests();
    }

    partial void OnSearchTextChanged(string value)
    {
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
        ErrorMessage = string.Empty;
        IsEditing = true;
        FormTitle = "Edit Guest";
        IsGuestFormOpen = true;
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
            FirstName = FirstName,
            LastName = LastName,
            PhoneNumber = PhoneNumber,
            Email = Email,
            Address = Address,
            IdType = IdType,
            IdNumber = IdNumber,
            Notes = Notes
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
                guest.Email.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        Guests.Clear();
        foreach (Guest guest in filteredGuests)
        {
            Guests.Add(guest);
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
