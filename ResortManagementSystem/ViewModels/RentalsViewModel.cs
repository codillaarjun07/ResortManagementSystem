using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ResortManagementSystem.Models;
using ResortManagementSystem.Services;

namespace ResortManagementSystem.ViewModels;

public partial class RentalsViewModel : ObservableObject
{
    private readonly RentalAssetRepository _rentalRepository = new();
    private readonly GuestRepository _guestRepository = new();
    private readonly DispatcherTimer _refreshTimer;
    private List<RentalAsset> _allAssets = [];

    public ObservableCollection<RentalAsset> Assets { get; } = [];
    public ObservableCollection<Guest> Guests { get; } = [];
    public ObservableCollection<string> StatusFilters { get; } = ["All", "Available", "Reserved", "Occupied", "Maintenance"];
    public ObservableCollection<string> AssetTypeFilters { get; } = ["All"];
    public ObservableCollection<string> RateTypeFilters { get; } = ["All", "Hourly", "Daily"];
    public ObservableCollection<string> RateTypes { get; } = ["Hourly", "Daily"];
    public ObservableCollection<string> OperationalStatuses { get; } = ["Available", "Maintenance"];
    public ObservableCollection<string> BookingStatuses { get; } = ["Reserved", "Occupied"];

    // INTEGRATED_ROOM_RENTAL_RESERVATIONS_V1:rentals-tabs
    [ObservableProperty] private int selectedWorkspaceTab;

    [ObservableProperty] private string searchText = string.Empty;
    [ObservableProperty] private string selectedStatusFilter = "All";
    [ObservableProperty] private string selectedAssetTypeFilter = "All";
    [ObservableProperty] private string selectedRateTypeFilter = "All";
    [ObservableProperty] private RentalAsset? selectedAsset;
    [ObservableProperty] private RentalAsset? quickAsset;
    [ObservableProperty] private bool isQuickActionsOpen;
    [ObservableProperty] private bool isAssetFormOpen;
    [ObservableProperty] private bool isBookingFormOpen;
    [ObservableProperty] private bool isDeleteConfirmationOpen;
    [ObservableProperty] private bool isEditingAsset;
    [ObservableProperty] private string assetFormTitle = "Add Rental Asset";
    [ObservableProperty] private string assetName = string.Empty;
    [ObservableProperty] private string assetType = "Cottage";
    [ObservableProperty] private string rateType = "Daily";
    [ObservableProperty] private decimal rateAmount;
    [ObservableProperty] private int capacity = 1;
    [ObservableProperty] private string assetStatus = "Available";
    [ObservableProperty] private string description = string.Empty;
    [ObservableProperty] private string imagePath = string.Empty;
    [ObservableProperty] private bool hasAssetImage;
    [ObservableProperty] private string amenities = string.Empty;
    [ObservableProperty] private string rentalRules = string.Empty;
    [ObservableProperty] private int minimumUnits = 1;
    [ObservableProperty] private Guest? selectedBookingGuest;
    [ObservableProperty] private DateTime bookingStartDate = DateTime.Today;
    [ObservableProperty] private string bookingStartTime = "08:00";
    [ObservableProperty] private DateTime bookingEndDate = DateTime.Today;
    [ObservableProperty] private string bookingEndTime = "17:00";
    [ObservableProperty] private string bookingStatus = "Reserved";
    [ObservableProperty] private string bookingNotes = string.Empty;
    [ObservableProperty] private int bookingUnits = 1;
    [ObservableProperty] private decimal bookingTotal;
    [ObservableProperty] private string errorMessage = string.Empty;
    [ObservableProperty] private string actionMessage = string.Empty;
    [ObservableProperty] private DateTime lastUpdated = DateTime.Now;

    public string LastUpdatedText => $"Live · updated {LastUpdated:h:mm:ss tt}";
    public string BookingRateText => SelectedAsset is null
        ? "Select a rental asset"
        : $"{SelectedAsset.RateDisplay} {SelectedAsset.RateSuffix}";
    public string BookingTotalText => $"Estimated total: P{BookingTotal:N2}";

    public RentalsViewModel()
    {
        LoadGuests();
        LoadAssets();
        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        _refreshTimer.Tick += (_, _) =>
        {
            if (!IsQuickActionsOpen && !IsAssetFormOpen && !IsBookingFormOpen && !IsDeleteConfirmationOpen)
            {
                LoadAssets();
            }
        };
        _refreshTimer.Start();
    }

    // INTEGRATED_ROOM_RENTAL_RESERVATIONS_V1:rentals-tab-refresh
    partial void OnSelectedWorkspaceTabChanged(int value)
    {
        if (value == 0)
        {
            LoadAssets();
        }
    }

    partial void OnSearchTextChanged(string value) => ApplyFilters();
    partial void OnSelectedStatusFilterChanged(string value) => ApplyFilters();
    partial void OnSelectedAssetTypeFilterChanged(string value) => ApplyFilters();
    partial void OnSelectedRateTypeFilterChanged(string value) => ApplyFilters();
    partial void OnImagePathChanged(string value) => HasAssetImage = !string.IsNullOrWhiteSpace(value);
    partial void OnBookingStartDateChanged(DateTime value) => CalculateBookingTotal();
    partial void OnBookingEndDateChanged(DateTime value) => CalculateBookingTotal();
    partial void OnBookingStartTimeChanged(string value) => CalculateBookingTotal();
    partial void OnBookingEndTimeChanged(string value) => CalculateBookingTotal();

    // INTEGRATED_ROOM_RENTAL_RESERVATIONS_V1:rentals-tab-commands
    [RelayCommand]
    private void ShowRentalAssets() => SelectedWorkspaceTab = 0;

    [RelayCommand]
    private void ShowRentalReservations() => SelectedWorkspaceTab = 1;

    [RelayCommand]
    private void RefreshAssets() => LoadAssets();

    [RelayCommand]
    private void OpenQuickActions(RentalAsset? asset)
    {
        if (asset is null) return;
        QuickAsset = asset;
        ActionMessage = string.Empty;
        ErrorMessage = string.Empty;
        IsQuickActionsOpen = true;
    }

    [RelayCommand]
    private void CloseQuickActions()
    {
        IsQuickActionsOpen = false;
        QuickAsset = null;
        ActionMessage = string.Empty;
    }

    [RelayCommand]
    private void AddAsset()
    {
        ClearAssetForm();
        IsEditingAsset = false;
        AssetFormTitle = "Add Rental Asset";
        IsAssetFormOpen = true;
    }

    [RelayCommand]
    private void EditAsset(RentalAsset? asset)
    {
        if (asset is null) return;
        SelectedAsset = asset;
        AssetName = asset.Name;
        AssetType = asset.AssetType;
        RateType = asset.RateType;
        RateAmount = asset.RateAmount;
        Capacity = asset.Capacity;
        AssetStatus = asset.Status.Equals("Maintenance", StringComparison.OrdinalIgnoreCase) ? "Maintenance" : "Available";
        Description = asset.Description;
        ImagePath = asset.ImagePath;
        Amenities = asset.Amenities;
        RentalRules = asset.RentalRules;
        MinimumUnits = asset.MinimumUnits;
        ErrorMessage = string.Empty;
        IsEditingAsset = true;
        AssetFormTitle = "Edit Rental Asset";
        IsAssetFormOpen = true;
        IsQuickActionsOpen = false;
    }

    [RelayCommand]
    private void SaveAsset()
    {
        ErrorMessage = string.Empty;
        if (string.IsNullOrWhiteSpace(AssetName) || string.IsNullOrWhiteSpace(AssetType))
        {
            ErrorMessage = "Asset name and type are required.";
            return;
        }
        if (AssetName.Trim().Length > 150 || AssetType.Trim().Length > 80)
        {
            ErrorMessage = "Asset name or type is too long.";
            return;
        }
        if (RateAmount <= 0 || Capacity <= 0 || MinimumUnits <= 0)
        {
            ErrorMessage = "Rate, capacity, and minimum rental must be greater than zero.";
            return;
        }
        if (RateType is not ("Hourly" or "Daily"))
        {
            ErrorMessage = "Rate type must be Hourly or Daily.";
            return;
        }

        RentalAsset asset = new()
        {
            Id = SelectedAsset?.Id ?? 0,
            Name = AssetName,
            AssetType = AssetType,
            RateType = RateType,
            RateAmount = RateAmount,
            Capacity = Capacity,
            Status = AssetStatus,
            Description = Description,
            ImagePath = ImagePath,
            Amenities = Amenities,
            RentalRules = RentalRules,
            MinimumUnits = MinimumUnits
        };

        try
        {
            if (IsEditingAsset) _rentalRepository.UpdateAsset(asset);
            else _rentalRepository.AddAsset(asset);
            IsAssetFormOpen = false;
            LoadAssets();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private void DeleteAsset(RentalAsset? asset)
    {
        if (asset is null) return;
        SelectedAsset = asset;
        IsQuickActionsOpen = false;
        IsDeleteConfirmationOpen = true;
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private void ConfirmDeleteAsset()
    {
        if (SelectedAsset is null) return;
        try
        {
            _rentalRepository.DeleteAsset(SelectedAsset.Id);
            IsDeleteConfirmationOpen = false;
            SelectedAsset = null;
            LoadAssets();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private void OpenBooking(RentalAsset? asset)
    {
        if (asset is null) return;
        if (asset.IsMaintenance)
        {
            ActionMessage = "Set this asset to Available before creating a booking.";
            return;
        }

        SelectedAsset = asset;
        SelectedBookingGuest = null;
        DateTime now = DateTime.Now;
        BookingStartDate = now.Date;
        BookingStartTime = now.TimeOfDay < TimeSpan.FromHours(8) ? "08:00" : now.ToString("HH:mm");
        if (asset.RateType == "Daily")
        {
            BookingEndDate = now.TimeOfDay < TimeSpan.FromHours(17) ? now.Date : now.Date.AddDays(1);
            BookingEndTime = "17:00";
        }
        else
        {
            DateTime hourlyEnd = now.AddHours(Math.Max(1, asset.MinimumUnits));
            BookingEndDate = hourlyEnd.Date;
            BookingEndTime = hourlyEnd.ToString("HH:mm");
        }
        BookingStatus = "Reserved";
        BookingNotes = string.Empty;
        ErrorMessage = string.Empty;
        IsQuickActionsOpen = false;
        IsBookingFormOpen = true;
        CalculateBookingTotal();
        OnPropertyChanged(nameof(BookingRateText));
    }

    [RelayCommand]
    private void SaveBooking()
    {
        ErrorMessage = string.Empty;
        if (SelectedAsset is null)
        {
            ErrorMessage = "Rental asset is required.";
            return;
        }
        if (SelectedBookingGuest is null)
        {
            ErrorMessage = "Guest is required.";
            return;
        }
        if (!TryBuildBookingWindow(out DateTime startAt, out DateTime endAt))
        {
            return;
        }

        CalculateBookingTotal(startAt, endAt);
        RentalBooking booking = new()
        {
            RentalAssetId = SelectedAsset.Id,
            GuestId = SelectedBookingGuest.Id,
            StartAt = startAt,
            EndAt = endAt,
            Units = BookingUnits,
            TotalAmount = BookingTotal,
            Status = BookingStatus,
            Notes = BookingNotes
        };

        try
        {
            _rentalRepository.CreateBooking(booking);
            IsBookingFormOpen = false;
            LoadAssets();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private void CheckIn(RentalAsset? asset)
    {
        if (asset is null) return;
        RunQuickAction(() => _rentalRepository.CheckIn(asset.Id), "Guest checked in successfully.");
    }

    [RelayCommand]
    private void CheckOut(RentalAsset? asset)
    {
        if (asset is null) return;
        RunQuickAction(() => _rentalRepository.CheckOut(asset.Id), "Rental completed and asset released.");
    }

    [RelayCommand]
    private void CancelReservation(RentalAsset? asset)
    {
        if (asset is null) return;
        RunQuickAction(() => _rentalRepository.CancelReservation(asset.Id), "Reservation cancelled.");
    }

    [RelayCommand]
    private void MarkMaintenance(RentalAsset? asset)
    {
        if (asset is null) return;
        RunQuickAction(() => _rentalRepository.SetOperationalStatus(asset.Id, "Maintenance"), "Asset marked for maintenance.");
    }

    [RelayCommand]
    private void MarkAvailable(RentalAsset? asset)
    {
        if (asset is null) return;
        RunQuickAction(() => _rentalRepository.SetOperationalStatus(asset.Id, "Available"), "Asset is available.");
    }

    [RelayCommand]
    private void Cancel()
    {
        IsAssetFormOpen = false;
        IsBookingFormOpen = false;
        IsDeleteConfirmationOpen = false;
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private void RemovePhoto() => ImagePath = string.Empty;

    public void SetAssetImage(string assetImagePath) => ImagePath = assetImagePath;

    private void RunQuickAction(Action action, string successMessage)
    {
        try
        {
            action();
            LoadAssets();
            QuickAsset = _allAssets.FirstOrDefault(x => x.Id == QuickAsset?.Id);
            ActionMessage = successMessage;
        }
        catch (Exception ex)
        {
            ActionMessage = ex.Message;
        }
    }

    private void LoadGuests()
    {
        Guests.Clear();
        foreach (Guest guest in _guestRepository.GetAllGuest())
        {
            Guests.Add(guest);
        }
    }

    private void LoadAssets()
    {
        int? quickId = QuickAsset?.Id;
        _allAssets = _rentalRepository.GetAllAssets();
        LoadAssetTypeFilters();
        ApplyFilters();
        LastUpdated = DateTime.Now;
        OnPropertyChanged(nameof(LastUpdatedText));
        if (quickId.HasValue)
        {
            QuickAsset = _allAssets.FirstOrDefault(x => x.Id == quickId.Value);
        }
    }

    private void ApplyFilters()
    {
        string search = SearchText.Trim();
        IEnumerable<RentalAsset> filtered = _allAssets;
        if (!string.IsNullOrWhiteSpace(search))
        {
            filtered = filtered.Where(asset =>
                asset.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                asset.AssetType.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                asset.Description.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                asset.Amenities.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                asset.ActiveGuestName.Contains(search, StringComparison.OrdinalIgnoreCase));
        }
        if (SelectedStatusFilter != "All")
            filtered = filtered.Where(asset => asset.EffectiveStatus == SelectedStatusFilter);
        if (SelectedAssetTypeFilter != "All")
            filtered = filtered.Where(asset => asset.AssetType == SelectedAssetTypeFilter);
        if (SelectedRateTypeFilter != "All")
            filtered = filtered.Where(asset => asset.RateType == SelectedRateTypeFilter);

        Assets.Clear();
        foreach (RentalAsset asset in filtered) Assets.Add(asset);
    }

    private void LoadAssetTypeFilters()
    {
        string current = SelectedAssetTypeFilter;
        AssetTypeFilters.Clear();
        AssetTypeFilters.Add("All");
        foreach (string type in _allAssets.Select(x => x.AssetType).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x))
            AssetTypeFilters.Add(type);
        SelectedAssetTypeFilter = AssetTypeFilters.Contains(current) ? current : "All";
    }

    private void ClearAssetForm()
    {
        SelectedAsset = null;
        AssetName = string.Empty;
        AssetType = "Cottage";
        RateType = "Daily";
        RateAmount = 0;
        Capacity = 1;
        AssetStatus = "Available";
        Description = string.Empty;
        ImagePath = string.Empty;
        Amenities = string.Empty;
        RentalRules = string.Empty;
        MinimumUnits = 1;
        ErrorMessage = string.Empty;
    }

    private bool TryBuildBookingWindow(out DateTime startAt, out DateTime endAt)
    {
        startAt = default;
        endAt = default;
        if (!TryParseTime(BookingStartTime, out TimeSpan startTime) || !TryParseTime(BookingEndTime, out TimeSpan endTime))
        {
            ErrorMessage = "Use valid times such as 08:00 or 5:00 PM.";
            return false;
        }

        startAt = BookingStartDate.Date.Add(startTime);
        endAt = BookingEndDate.Date.Add(endTime);
        if (endAt <= startAt)
        {
            ErrorMessage = "Rental end must be later than rental start.";
            return false;
        }
        return true;
    }

    private void CalculateBookingTotal()
    {
        if (SelectedAsset is null) return;
        if (!TryParseTime(BookingStartTime, out TimeSpan startTime) || !TryParseTime(BookingEndTime, out TimeSpan endTime)) return;
        DateTime startAt = BookingStartDate.Date.Add(startTime);
        DateTime endAt = BookingEndDate.Date.Add(endTime);
        if (endAt <= startAt) return;
        CalculateBookingTotal(startAt, endAt);
    }

    private void CalculateBookingTotal(DateTime startAt, DateTime endAt)
    {
        if (SelectedAsset is null) return;
        double rawUnits = SelectedAsset.RateType == "Hourly"
            ? (endAt - startAt).TotalHours
            : (endAt - startAt).TotalDays;
        int units = Math.Max(SelectedAsset.MinimumUnits, (int)Math.Ceiling(rawUnits));
        BookingUnits = units;
        BookingTotal = SelectedAsset.RateAmount * units;
        OnPropertyChanged(nameof(BookingTotalText));
    }

    private static bool TryParseTime(string value, out TimeSpan time)
    {
        string[] formats = ["H:mm", "HH:mm", "h:mm tt", "hh:mm tt"];
        if (DateTime.TryParseExact(value.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out DateTime parsed))
        {
            time = parsed.TimeOfDay;
            return true;
        }
        time = default;
        return false;
    }
}
