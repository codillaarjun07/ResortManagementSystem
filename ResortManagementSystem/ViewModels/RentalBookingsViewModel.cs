using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ResortManagementSystem.Models;
using ResortManagementSystem.Services;

namespace ResortManagementSystem.ViewModels;

public partial class RentalBookingsViewModel : ObservableObject
{
    private readonly RentalBookingRepository _repository = new();
    private readonly DispatcherTimer _refreshTimer;
    private List<RentalBookingSummary> _allBookings = [];

    public ObservableCollection<RentalBookingSummary> Bookings { get; } = [];
    public ObservableCollection<string> StatusFilters { get; } =
        ["All", "Reserved", "Occupied", "Completed", "Cancelled"];

    [ObservableProperty] private string searchText = string.Empty;
    [ObservableProperty] private string selectedStatusFilter = "All";
    [ObservableProperty] private RentalBookingSummary? selectedBooking;
    [ObservableProperty] private bool isCancelConfirmationOpen;
    [ObservableProperty] private string actionMessage = string.Empty;
    [ObservableProperty] private DateTime lastUpdated = DateTime.Now;

    public string LastUpdatedText => string.Format("Live · updated {0:h:mm:ss tt}", LastUpdated);
    public string EmptyMessage => Bookings.Count == 0
        ? "No rental reservations match the current search."
        : string.Empty;

    public RentalBookingsViewModel()
    {
        LoadBookings();
        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        _refreshTimer.Tick += (_, _) =>
        {
            if (!IsCancelConfirmationOpen)
            {
                LoadBookings();
            }
        };
        _refreshTimer.Start();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilters();
    partial void OnSelectedStatusFilterChanged(string value) => ApplyFilters();

    [RelayCommand]
    private void RefreshBookings() => LoadBookings();

    [RelayCommand]
    private void CheckIn(RentalBookingSummary? booking)
    {
        if (booking is null || !booking.CanCheckIn) return;
        RunStatusUpdate(booking, "Reserved", "Occupied", "Rental guest checked in.");
    }

    [RelayCommand]
    private void Complete(RentalBookingSummary? booking)
    {
        if (booking is null || !booking.CanComplete) return;
        RunStatusUpdate(booking, "Occupied", "Completed", "Rental completed and the asset is available again.");
    }

    [RelayCommand]
    private void CancelBooking(RentalBookingSummary? booking)
    {
        if (booking is null || !booking.CanCancel) return;
        SelectedBooking = booking;
        IsCancelConfirmationOpen = true;
        ActionMessage = string.Empty;
    }

    [RelayCommand]
    private void ConfirmCancel()
    {
        if (SelectedBooking is null) return;
        RunStatusUpdate(SelectedBooking, "Reserved", "Cancelled", "Rental reservation cancelled.");
        IsCancelConfirmationOpen = false;
        SelectedBooking = null;
    }

    [RelayCommand]
    private void CloseCancel()
    {
        IsCancelConfirmationOpen = false;
        SelectedBooking = null;
    }

    private void RunStatusUpdate(
        RentalBookingSummary booking,
        string expectedStatus,
        string newStatus,
        string successMessage)
    {
        try
        {
            _repository.UpdateStatus(booking.Id, expectedStatus, newStatus);
            ActionMessage = successMessage;
            LoadBookings();
        }
        catch (Exception ex)
        {
            ActionMessage = ex.Message;
        }
    }

    private void LoadBookings()
    {
        try
        {
            _allBookings = _repository.GetAllBookings();
            ApplyFilters();
            LastUpdated = DateTime.Now;
            OnPropertyChanged(nameof(LastUpdatedText));
            ActionMessage = string.Empty;
        }
        catch (Exception ex)
        {
            _allBookings = [];
            ApplyFilters();
            ActionMessage = "Could not load rental reservations: " + ex.Message;
        }
    }

    private void ApplyFilters()
    {
        IEnumerable<RentalBookingSummary> filtered = _allBookings;
        string search = SearchText.Trim();
        if (!string.IsNullOrWhiteSpace(search))
        {
            filtered = filtered.Where(booking =>
                booking.AssetName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                booking.AssetType.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                booking.GuestName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                booking.GuestPhoneNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                booking.GuestEmail.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                booking.Notes.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        if (!SelectedStatusFilter.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            filtered = filtered.Where(booking =>
                booking.Status.Equals(SelectedStatusFilter, StringComparison.OrdinalIgnoreCase));
        }

        Bookings.Clear();
        foreach (RentalBookingSummary booking in filtered)
        {
            Bookings.Add(booking);
        }
        OnPropertyChanged(nameof(EmptyMessage));
    }
}
