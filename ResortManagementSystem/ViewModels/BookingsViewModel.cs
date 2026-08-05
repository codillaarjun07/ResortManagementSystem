using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Threading;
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
    private readonly DispatcherTimer _refreshTimer;
    private List<Reservation> _allReservations = [];
    private DateTime _lastCleanupUtc = DateTime.MinValue;

    public ObservableCollection<Reservation> Reservations { get; } = [];
    public ObservableCollection<Guest> Guests { get; } = [];
    public ObservableCollection<Room> Rooms { get; } = [];
    public ObservableCollection<Payment> ProfilePayments { get; } = [];
    public ObservableCollection<string> StatusFilters { get; } =
        ["All", "Pending", "Confirmed", "Reserved", "Checked In", "Checked Out", "Cancelled", "Expired"];
    public ObservableCollection<string> ReservationStatuses { get; } =
        ["Pending", "Confirmed", "Reserved", "Checked In", "Checked Out", "Cancelled", "Expired"];

    [ObservableProperty] private string searchText = string.Empty;
    [ObservableProperty] private string selectedStatusFilter = "All";
    [ObservableProperty] private Reservation? selectedReservation;
    [ObservableProperty] private Guest? selectedGuest;
    [ObservableProperty] private Room? selectedRoom;
    [ObservableProperty] private bool isReservationFormOpen;
    [ObservableProperty] private bool isDeleteConfirmationOpen;
    [ObservableProperty] private bool isGuestProfileOpen;
    [ObservableProperty] private bool isEditing;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string formTitle = "Add Reservation";
    [ObservableProperty] private DateTime checkInDate = DateTime.Today;
    [ObservableProperty] private DateTime checkOutDate = DateTime.Today.AddDays(1);
    [ObservableProperty] private string checkInTime = "14:00";
    [ObservableProperty] private string checkOutTime = "12:00";
    [ObservableProperty] private int nights = 1;
    [ObservableProperty] private decimal totalAmount;
    [ObservableProperty] private string reservationStatus = "Pending";
    [ObservableProperty] private string notes = string.Empty;
    [ObservableProperty] private string errorMessage = string.Empty;
    [ObservableProperty] private Reservation? profileReservation;
    [ObservableProperty] private DateTime lastUpdated = DateTime.Now;

    public string LastUpdatedText => $"Live · updated {LastUpdated:h:mm:ss tt}";
    public string ProfilePaymentEmptyText => ProfilePayments.Count == 0 ? "No payment transactions recorded yet." : string.Empty;

    public BookingsViewModel()
    {
        RunMaintenanceAndRefresh();
        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };
        _refreshTimer.Tick += (_, _) =>
        {
            if (!IsReservationFormOpen && !IsDeleteConfirmationOpen && !IsGuestProfileOpen && !IsBusy)
                RunMaintenanceAndRefresh();
        };
        _refreshTimer.Start();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilters();
    partial void OnSelectedStatusFilterChanged(string value) => ApplyFilters();
    partial void OnSelectedRoomChanged(Room? value) => CalculateTotals();

    partial void OnCheckInDateChanged(DateTime value)
    {
        if (CheckOutDate <= value)
        {
            CheckOutDate = value.AddDays(1);
            return;
        }
        CalculateTotals();
    }

    partial void OnCheckOutDateChanged(DateTime value) => CalculateTotals();

    [RelayCommand]
    private void RefreshReservations() => RunMaintenanceAndRefresh(forceCleanup: true);

    [RelayCommand]
    private void OpenGuestProfile(Reservation? reservation)
    {
        if (reservation is null) return;
        ProfileReservation = reservation;
        LoadProfilePayments(reservation.Id);
        IsGuestProfileOpen = true;
    }

    [RelayCommand]
    private void CloseGuestProfile()
    {
        IsGuestProfileOpen = false;
        ProfileReservation = null;
        ProfilePayments.Clear();
        OnPropertyChanged(nameof(ProfilePaymentEmptyText));
    }

    [RelayCommand] private void Confirm(Reservation? reservation) => ChangeStatus(reservation, "Confirmed");
    [RelayCommand] private void CancelReservation(Reservation? reservation) => ChangeStatus(reservation, "Cancelled");
    [RelayCommand] private void CheckIn(Reservation? reservation) => ChangeStatus(reservation, "Checked In");
    [RelayCommand] private void CheckOut(Reservation? reservation) => ChangeStatus(reservation, "Checked Out");

    [RelayCommand]
    private void AssignRoom(Reservation? reservation)
    {
        if (reservation is null) return;
        EditReservation(reservation);
        FormTitle = "Assign / Update Room";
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
        if (reservation is null) return;
        SelectedReservation = reservation;
        SelectedGuest = Guests.FirstOrDefault(guest => guest.Id == reservation.GuestId);
        SelectedRoom = Rooms.FirstOrDefault(room => room.Id == reservation.RoomId);
        CheckInDate = reservation.CheckInDate;
        CheckOutDate = reservation.CheckOutDate;
        CheckInTime = reservation.CheckInTime;
        CheckOutTime = reservation.CheckOutTime;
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
        if (reservation is null) return;
        SelectedReservation = reservation;
        IsDeleteConfirmationOpen = true;
    }

    [RelayCommand]
    private void ConfirmDelete()
    {
        if (SelectedReservation is null) return;
        try
        {
            _reservationRepository.DeleteReservation(SelectedReservation.Id);
            IsDeleteConfirmationOpen = false;
            SelectedReservation = null;
            RefreshAfterSave();
        }
        catch (Exception ex)
        {
            ErrorMessage = "Could not delete reservation: " + ex.Message;
        }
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
        if (SelectedRoom.Status is "Maintenance" or "Cleaning")
        {
            ErrorMessage = "The selected room is not available for assignment.";
            return;
        }
        if (CheckOutDate.Date <= CheckInDate.Date)
        {
            ErrorMessage = "Check-out date must be after check-in date.";
            return;
        }
        if (!IsEditing && CheckInDate.Date < DateTime.Today)
        {
            ErrorMessage = "Check-in date cannot be in the past.";
            return;
        }
        if (!TryNormalizeTime(CheckInTime, out string normalizedCheckIn) ||
            !TryNormalizeTime(CheckOutTime, out string normalizedCheckOut))
        {
            ErrorMessage = "Use a valid time such as 14:00 or 2:00 PM.";
            return;
        }
        if ((Notes ?? string.Empty).Length > 1000)
        {
            ErrorMessage = "Special requests cannot exceed 1,000 characters.";
            return;
        }

        CalculateTotals();
        int reservationId = IsEditing ? SelectedReservation?.Id ?? 0 : 0;
        Reservation reservation = new()
        {
            Id = reservationId,
            GuestId = SelectedGuest.Id,
            RoomId = SelectedRoom.Id,
            CheckInDate = CheckInDate.Date,
            CheckOutDate = CheckOutDate.Date,
            CheckInTime = normalizedCheckIn,
            CheckOutTime = normalizedCheckOut,
            Nights = Nights,
            TotalAmount = TotalAmount,
            Status = ReservationStatus,
            Notes = InputSanitizer.MultiLine(Notes, 1000),
            Version = SelectedReservation?.Version ?? 1
        };

        IsBusy = true;
        try
        {
            ReservationSaveResult result = _reservationRepository.SaveReservationAtomic(reservation, IsEditing);
            if (!result.Success)
            {
                ErrorMessage = result.Message;
                return;
            }

            IsReservationFormOpen = false;
            RefreshAfterSave();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        IsReservationFormOpen = false;
        IsDeleteConfirmationOpen = false;
        ErrorMessage = string.Empty;
    }

    private void ChangeStatus(Reservation? reservation, string status)
    {
        if (reservation is null || IsBusy) return;
        ErrorMessage = string.Empty;
        IsBusy = true;
        try
        {
            ReservationSaveResult result = _reservationRepository.UpdateReservationStatusAtomic(
                reservation.Id,
                reservation.Version,
                status);
            if (!result.Success)
            {
                ErrorMessage = result.Message;
                return;
            }
            RefreshAfterStatusChange(reservation.Id);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void LoadLookups()
    {
        Guests.Clear();
        foreach (Guest guest in _guestRepository.GetAllGuest()) Guests.Add(guest);

        Rooms.Clear();
        foreach (Room room in _roomRepository.GetAllRooms()) Rooms.Add(room);
    }

    private void LoadReservations()
    {
        int? profileId = ProfileReservation?.Id;
        _allReservations = _reservationRepository.GetAllReservations();
        ApplyFilters();
        LastUpdated = DateTime.Now;
        OnPropertyChanged(nameof(LastUpdatedText));

        if (profileId.HasValue)
        {
            ProfileReservation = _allReservations.FirstOrDefault(x => x.Id == profileId.Value);
            if (ProfileReservation is not null) LoadProfilePayments(ProfileReservation.Id);
        }
    }

    private void ApplyFilters()
    {
        string search = SearchText.Trim();
        IEnumerable<Reservation> filtered = _allReservations;
        if (!string.IsNullOrWhiteSpace(search))
        {
            filtered = filtered.Where(reservation =>
                reservation.GuestName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                reservation.GuestPhoneNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                reservation.GuestEmail.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                reservation.RoomNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                reservation.RoomType.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                reservation.Notes.Contains(search, StringComparison.OrdinalIgnoreCase));
        }
        if (SelectedStatusFilter != "All")
            filtered = filtered.Where(reservation => reservation.Status == SelectedStatusFilter);

        Reservations.Clear();
        foreach (Reservation reservation in filtered) Reservations.Add(reservation);
    }

    private void LoadProfilePayments(int reservationId)
    {
        ProfilePayments.Clear();
        foreach (Payment payment in _reservationRepository.GetPaymentsForReservation(reservationId))
            ProfilePayments.Add(payment);
        OnPropertyChanged(nameof(ProfilePaymentEmptyText));
    }

    private void RefreshAfterStatusChange(int reservationId)
    {
        bool reopenProfile = IsGuestProfileOpen && ProfileReservation?.Id == reservationId;
        RefreshAfterSave();
        if (reopenProfile)
        {
            Reservation? updated = _allReservations.FirstOrDefault(x => x.Id == reservationId);
            if (updated is not null) OpenGuestProfile(updated);
        }
    }

    private void RunMaintenanceAndRefresh(bool forceCleanup = false)
    {
        try
        {
            if (forceCleanup || DateTime.UtcNow - _lastCleanupUtc >= TimeSpan.FromMinutes(1))
            {
                _reservationRepository.ExpireAbandonedPendingReservations();
                _lastCleanupUtc = DateTime.UtcNow;
            }
            RefreshAfterSave();
        }
        catch (Exception ex)
        {
            ErrorMessage = "Could not refresh reservations: " + ex.Message;
        }
    }

    private void RefreshAfterSave()
    {
        LoadLookups();
        LoadReservations();

        // GUEST_MANAGEMENT_ROOM_PRESELECT_V1
        int? pendingGuestId = GuestReservationLaunchContext.Consume("Room");
        if (pendingGuestId.HasValue)
        {
            AddReservation();
            SelectedGuest = Guests.FirstOrDefault(guest => guest.Id == pendingGuestId.Value);
            CalculateTotals();
        }
    }

    private void ClearForm()
    {
        SelectedReservation = null;
        SelectedGuest = Guests.FirstOrDefault();
        SelectedRoom = Rooms.FirstOrDefault(room => room.EffectiveStatus == "Available")
            ?? Rooms.FirstOrDefault(room => room.Status is not ("Maintenance" or "Cleaning"));
        CheckInDate = DateTime.Today;
        CheckOutDate = DateTime.Today.AddDays(1);
        CheckInTime = "14:00";
        CheckOutTime = "12:00";
        ReservationStatus = "Pending";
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

    private static bool TryNormalizeTime(string value, out string normalized)
    {
        string[] formats = ["H:mm", "HH:mm", "h:mm tt", "hh:mm tt"];
        if (DateTime.TryParseExact(
                value.Trim(),
                formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces,
                out DateTime parsed))
        {
            normalized = parsed.ToString("HH:mm", CultureInfo.InvariantCulture);
            return true;
        }

        normalized = string.Empty;
        return false;
    }
}
