using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ResortManagementSystem.Models;
using ResortManagementSystem.Services;

namespace ResortManagementSystem.ViewModels;

public partial class BookingsViewModel : ObservableObject
{
    private readonly ReservationRepository _reservationRepository = new();
    private readonly GuestRepository _guestRepository = new();
    private readonly RoomRepository _roomRepository = new();
    private List<Reservation> _allReservations = [];

    public ObservableCollection<Reservation> Reservations { get; } = [];
    public ObservableCollection<Guest> Guests { get; } = [];
    public ObservableCollection<Room> Rooms { get; } = [];
    public ObservableCollection<string> StatusFilters { get; } = ["All", "Reserved", "Checked In", "Checked Out", "Cancelled"];
    public ObservableCollection<string> ReservationStatuses { get; } = ["Reserved", "Checked In", "Checked Out", "Cancelled"];

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private string selectedStatusFilter = "All";

    [ObservableProperty]
    private Reservation? selectedReservation;

    [ObservableProperty]
    private Guest? selectedGuest;

    [ObservableProperty]
    private Room? selectedRoom;

    [ObservableProperty]
    private bool isReservationFormOpen;

    [ObservableProperty]
    private bool isDeleteConfirmationOpen;

    [ObservableProperty]
    private bool isEditing;

    [ObservableProperty]
    private string formTitle = "Add Reservation";

    [ObservableProperty]
    private DateTime checkInDate = DateTime.Today;

    [ObservableProperty]
    private DateTime checkOutDate = DateTime.Today.AddDays(1);

    [ObservableProperty]
    private int nights = 1;

    [ObservableProperty]
    private decimal totalAmount;

    [ObservableProperty]
    private string reservationStatus = "Reserved";

    [ObservableProperty]
    private string notes = string.Empty;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    public BookingsViewModel()
    {
        LoadLookups();
        LoadReservations();
    }

    partial void OnSearchTextChanged(string value)
    {
        ApplyFilters();
    }

    partial void OnSelectedStatusFilterChanged(string value)
    {
        ApplyFilters();
    }

    partial void OnSelectedRoomChanged(Room? value)
    {
        CalculateTotals();
    }

    partial void OnCheckInDateChanged(DateTime value)
    {
        if (CheckOutDate <= value)
        {
            CheckOutDate = value.AddDays(1);
            return;
        }

        CalculateTotals();
    }

    partial void OnCheckOutDateChanged(DateTime value)
    {
        CalculateTotals();
    }

    [RelayCommand]
    private void AddReservation()
    {
        ClearForm();
        IsEditing = false;
        FormTitle = "Add Reservation";
        IsReservationFormOpen = true;
    }

    [RelayCommand]
    private void EditReservation(Reservation? reservation)
    {
        if (reservation is null)
        {
            return;
        }

        SelectedReservation = reservation;
        SelectedGuest = Guests.FirstOrDefault(guest => guest.Id == reservation.GuestId);
        SelectedRoom = Rooms.FirstOrDefault(room => room.Id == reservation.RoomId);
        CheckInDate = reservation.CheckInDate;
        CheckOutDate = reservation.CheckOutDate;
        Nights = reservation.Nights;
        TotalAmount = reservation.TotalAmount;
        ReservationStatus = reservation.Status;
        Notes = reservation.Notes;
        ErrorMessage = string.Empty;
        IsEditing = true;
        FormTitle = "Edit Reservation";
        IsReservationFormOpen = true;
    }

    [RelayCommand]
    private void DeleteReservation(Reservation? reservation)
    {
        if (reservation is null)
        {
            return;
        }

        SelectedReservation = reservation;
        IsDeleteConfirmationOpen = true;
    }

    [RelayCommand]
    private void ConfirmDelete()
    {
        if (SelectedReservation is null)
        {
            return;
        }

        _reservationRepository.DeleteReservation(SelectedReservation.Id);
        IsDeleteConfirmationOpen = false;
        SelectedReservation = null;
        RefreshAfterSave();
    }

    [RelayCommand]
    private void Save()
    {
        ErrorMessage = string.Empty;

        if (SelectedGuest is null)
        {
            ErrorMessage = "Guest is required.";
            return;
        }

        if (SelectedRoom is null)
        {
            ErrorMessage = "Room is required.";
            return;
        }

        if (CheckOutDate.Date <= CheckInDate.Date)
        {
            ErrorMessage = "Check-out date must be after check-in date.";
            return;
        }

        int reservationId = IsEditing ? SelectedReservation?.Id ?? 0 : 0;
        if (_reservationRepository.HasOverlappingReservation(
            SelectedRoom.Id,
            CheckInDate.Date,
            CheckOutDate.Date,
            reservationId))
        {
            ErrorMessage = "This room already has a reservation for the selected dates.";
            return;
        }

        CalculateTotals();

        Reservation reservation = new()
        {
            Id = reservationId,
            GuestId = SelectedGuest.Id,
            RoomId = SelectedRoom.Id,
            CheckInDate = CheckInDate.Date,
            CheckOutDate = CheckOutDate.Date,
            Nights = Nights,
            TotalAmount = TotalAmount,
            Status = ReservationStatus,
            Notes = Notes
        };

        if (IsEditing)
        {
            _reservationRepository.UpdateReservation(reservation);
        }
        else
        {
            _reservationRepository.AddReservation(reservation);
        }

        IsReservationFormOpen = false;
        RefreshAfterSave();
    }

    [RelayCommand]
    private void Cancel()
    {
        IsReservationFormOpen = false;
        IsDeleteConfirmationOpen = false;
        ErrorMessage = string.Empty;
    }

    private void LoadLookups()
    {
        Guests.Clear();
        foreach (Guest guest in _guestRepository.GetAllGuest())
        {
            Guests.Add(guest);
        }

        Rooms.Clear();
        foreach (Room room in _roomRepository.GetAllRooms())
        {
            Rooms.Add(room);
        }
    }

    private void LoadReservations()
    {
        _allReservations = _reservationRepository.GetAllReservations();
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        string search = SearchText.Trim();
        IEnumerable<Reservation> filteredReservations = _allReservations;

        if (!string.IsNullOrWhiteSpace(search))
        {
            filteredReservations = filteredReservations.Where(reservation =>
                reservation.GuestName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                reservation.RoomNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                reservation.RoomType.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                reservation.Notes.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        if (SelectedStatusFilter != "All")
        {
            filteredReservations = filteredReservations.Where(reservation => reservation.Status == SelectedStatusFilter);
        }

        Reservations.Clear();
        foreach (Reservation reservation in filteredReservations)
        {
            Reservations.Add(reservation);
        }
    }

    private void RefreshAfterSave()
    {
        LoadLookups();
        LoadReservations();
    }

    private void ClearForm()
    {
        SelectedReservation = null;
        SelectedGuest = Guests.FirstOrDefault();
        SelectedRoom = Rooms.FirstOrDefault(room => room.Status != "Maintenance") ?? Rooms.FirstOrDefault();
        CheckInDate = DateTime.Today;
        CheckOutDate = DateTime.Today.AddDays(1);
        ReservationStatus = "Reserved";
        Notes = string.Empty;
        ErrorMessage = string.Empty;
        CalculateTotals();
    }

    private void CalculateTotals()
    {
        int calculatedNights = (CheckOutDate.Date - CheckInDate.Date).Days;
        Nights = calculatedNights > 0 ? calculatedNights : 0;
        TotalAmount = (SelectedRoom?.PricePerNight ?? 0) * Nights;
    }
}
