using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ResortManagementSystem.Models;
using ResortManagementSystem.Services;

namespace ResortManagementSystem.ViewModels;

public partial class RoomsViewModel : ObservableObject
{
    private readonly RoomRepository _roomRepository = new();
    private readonly DispatcherTimer _refreshTimer;
    private List<Room> _allRooms = [];

    public ObservableCollection<Room> Rooms { get; } = [];
    public ObservableCollection<string> StatusFilters { get; } = ["All", "Available", "Reserved", "Occupied", "Cleaning", "Maintenance"];
    public ObservableCollection<string> RoomStatuses { get; } = ["Available", "Cleaning", "Maintenance"];
    public ObservableCollection<string> RoomTypeFilters { get; } = ["All"];
    public ObservableCollection<string> BudgetFilters { get; } = ["All", "Below 1,000", "1,000-3,000", "3,000-7,000", "Above 7,000"];
    public ObservableCollection<string> CapacityFilters { get; } = ["All", "1-2 guests", "3-4 guests", "5+ guests"];

    // INTEGRATED_ROOM_RENTAL_RESERVATIONS_V1:rooms-tabs
    [ObservableProperty] private int selectedWorkspaceTab;

    [ObservableProperty] private string searchText = string.Empty;
    [ObservableProperty] private string selectedStatusFilter = "All";
    [ObservableProperty] private string selectedRoomTypeFilter = "All";
    [ObservableProperty] private string selectedBudgetFilter = "All";
    [ObservableProperty] private string selectedCapacityFilter = "All";
    [ObservableProperty] private Room? selectedRoom;
    [ObservableProperty] private Room? occupancyRoom;
    [ObservableProperty] private bool isOccupancyProfileOpen;
    [ObservableProperty] private bool isRoomFormOpen;
    [ObservableProperty] private bool isDeleteConfirmationOpen;
    [ObservableProperty] private bool isEditing;
    [ObservableProperty] private string formTitle = "Add Room";
    [ObservableProperty] private string roomNumber = string.Empty;
    [ObservableProperty] private string roomType = string.Empty;
    [ObservableProperty] private decimal pricePerNight;
    [ObservableProperty] private int capacity = 1;
    [ObservableProperty] private string roomStatus = "Available";
    [ObservableProperty] private string description = string.Empty;
    [ObservableProperty] private string imagePath = string.Empty;
    [ObservableProperty] private bool hasRoomImage;
    [ObservableProperty] private string amenities = string.Empty;
    [ObservableProperty] private string bedType = string.Empty;
    [ObservableProperty] private decimal rating;
    [ObservableProperty] private string errorMessage = string.Empty;
    [ObservableProperty] private DateTime lastUpdated = DateTime.Now;

    public string LastUpdatedText => $"Live · updated {LastUpdated:h:mm:ss tt}";

    public RoomsViewModel()
    {
        LoadRooms();
        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        _refreshTimer.Tick += (_, _) =>
        {
            if (!IsRoomFormOpen && !IsDeleteConfirmationOpen && !IsOccupancyProfileOpen)
            {
                LoadRooms();
            }
        };
        _refreshTimer.Start();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilters();
    partial void OnSelectedStatusFilterChanged(string value) => ApplyFilters();
    partial void OnSelectedRoomTypeFilterChanged(string value) => ApplyFilters();
    partial void OnSelectedBudgetFilterChanged(string value) => ApplyFilters();
    partial void OnSelectedCapacityFilterChanged(string value) => ApplyFilters();
    partial void OnImagePathChanged(string value) => HasRoomImage = !string.IsNullOrWhiteSpace(value);

    // INTEGRATED_ROOM_RENTAL_RESERVATIONS_V1:rooms-tab-commands
    [RelayCommand]
    private void ShowLiveRooms() => SelectedWorkspaceTab = 0;

    [RelayCommand]
    private void ShowRoomReservations() => SelectedWorkspaceTab = 1;

    [RelayCommand]
    private void RefreshRooms() => LoadRooms();

    [RelayCommand]
    private void OpenOccupancy(Room? room)
    {
        // ROOM_CLICK_OCCUPANCY_PATCH_V1
        if (room is null) return;

        // Open the room details for every room. Occupied rooms show the current
        // guest, while available/reserved rooms show an accurate empty state.
        OccupancyRoom = room;
        IsOccupancyProfileOpen = true;
    }

    [RelayCommand]
    private void CloseOccupancy()
    {
        IsOccupancyProfileOpen = false;
        OccupancyRoom = null;
    }

    [RelayCommand]
    private void AddRoom()
    {
        ClearForm();
        IsEditing = false;
        FormTitle = "Add Room";
        IsRoomFormOpen = true;
    }

    [RelayCommand]
    private void EditRoom(Room? room)
    {
        if (room is null) return;
        SelectedRoom = room;
        RoomNumber = room.RoomNumber;
        RoomType = room.RoomType;
        PricePerNight = room.PricePerNight;
        Capacity = room.Capacity;
        RoomStatus = room.Status is "Occupied" or "Reserved" ? "Available" : room.Status;
        Description = room.Description;
        ImagePath = room.ImagePath;
        Amenities = room.Amenities;
        BedType = room.BedType;
        Rating = room.Rating;
        ErrorMessage = string.Empty;
        IsEditing = true;
        FormTitle = "Edit Room";
        IsRoomFormOpen = true;
    }

    [RelayCommand]
    private void DeleteRoom(Room? room)
    {
        if (room is null) return;
        SelectedRoom = room;
        IsDeleteConfirmationOpen = true;
    }

    [RelayCommand]
    private void ConfirmDelete()
    {
        if (SelectedRoom is null) return;
        _roomRepository.DeleteRoom(SelectedRoom.Id);
        IsDeleteConfirmationOpen = false;
        SelectedRoom = null;
        LoadRooms();
    }

    [RelayCommand]
    private void Save()
    {
        ErrorMessage = string.Empty;
        if (string.IsNullOrWhiteSpace(RoomNumber) || string.IsNullOrWhiteSpace(RoomType))
        {
            ErrorMessage = "Room number and room type are required.";
            return;
        }
        if (PricePerNight <= 0 || Capacity <= 0)
        {
            ErrorMessage = "Price and capacity must be greater than zero.";
            return;
        }
        if (Rating < 0 || Rating > 5)
        {
            ErrorMessage = "Rating must be between 0 and 5.";
            return;
        }

        Room room = new()
        {
            Id = SelectedRoom?.Id ?? 0,
            RoomNumber = RoomNumber,
            RoomType = RoomType,
            PricePerNight = PricePerNight,
            Capacity = Capacity,
            Status = RoomStatus,
            Description = Description,
            ImagePath = ImagePath,
            Amenities = Amenities,
            BedType = BedType,
            Rating = Rating
        };

        if (IsEditing) _roomRepository.UpdateRoom(room);
        else _roomRepository.AddRoom(room);

        IsRoomFormOpen = false;
        LoadRooms();
    }

    [RelayCommand]
    private void Cancel()
    {
        IsRoomFormOpen = false;
        IsDeleteConfirmationOpen = false;
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private void RemovePhoto() => ImagePath = string.Empty;

    public void SetRoomImage(string roomImagePath) => ImagePath = roomImagePath;

    private void LoadRooms()
    {
        _allRooms = _roomRepository.GetAllRooms();
        LoadRoomTypeFilters();
        ApplyFilters();
        LastUpdated = DateTime.Now;
        OnPropertyChanged(nameof(LastUpdatedText));
    }

    private void ApplyFilters()
    {
        string search = SearchText.Trim();
        IEnumerable<Room> filtered = _allRooms;
        if (!string.IsNullOrWhiteSpace(search))
        {
            filtered = filtered.Where(room =>
                room.RoomNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                room.RoomType.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                room.Description.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                room.ActiveGuestName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                room.ActiveGuestContact.Contains(search, StringComparison.OrdinalIgnoreCase));
        }
        if (SelectedStatusFilter != "All")
            filtered = filtered.Where(room => room.EffectiveStatus == SelectedStatusFilter);
        if (SelectedRoomTypeFilter != "All")
            filtered = filtered.Where(room => room.RoomType == SelectedRoomTypeFilter);

        filtered = SelectedBudgetFilter switch
        {
            "Below 1,000" => filtered.Where(room => room.PricePerNight < 1000),
            "1,000-3,000" => filtered.Where(room => room.PricePerNight >= 1000 && room.PricePerNight <= 3000),
            "3,000-7,000" => filtered.Where(room => room.PricePerNight > 3000 && room.PricePerNight <= 7000),
            "Above 7,000" => filtered.Where(room => room.PricePerNight > 7000),
            _ => filtered
        };
        filtered = SelectedCapacityFilter switch
        {
            "1-2 guests" => filtered.Where(room => room.Capacity is >= 1 and <= 2),
            "3-4 guests" => filtered.Where(room => room.Capacity is >= 3 and <= 4),
            "5+ guests" => filtered.Where(room => room.Capacity >= 5),
            _ => filtered
        };

        Rooms.Clear();
        foreach (Room room in filtered) Rooms.Add(room);
    }

    private void LoadRoomTypeFilters()
    {
        string current = SelectedRoomTypeFilter;
        RoomTypeFilters.Clear();
        RoomTypeFilters.Add("All");
        foreach (string type in _allRooms.Select(room => room.RoomType).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x))
            RoomTypeFilters.Add(type);
        SelectedRoomTypeFilter = RoomTypeFilters.Contains(current) ? current : "All";
    }

    private void ClearForm()
    {
        SelectedRoom = null;
        RoomNumber = string.Empty;
        RoomType = string.Empty;
        PricePerNight = 0;
        Capacity = 1;
        RoomStatus = "Available";
        Description = string.Empty;
        ImagePath = string.Empty;
        Amenities = string.Empty;
        BedType = string.Empty;
        Rating = 0;
        ErrorMessage = string.Empty;
    }
}
