using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ResortManagementSystem.Models;
using ResortManagementSystem.Services;

namespace ResortManagementSystem.ViewModels;

public partial class RoomsViewModel : ObservableObject
{
    private readonly RoomRepository _roomRepository = new();
    private List<Room> _allRooms = [];

    public ObservableCollection<Room> Rooms { get; } = [];
    public ObservableCollection<string> StatusFilters { get; } = ["All", "Available", "Occupied", "Maintenance"];
    public ObservableCollection<string> RoomStatuses { get; } = ["Available", "Occupied", "Maintenance"];
    public ObservableCollection<string> RoomTypeFilters { get; } = ["All"];
    public ObservableCollection<string> BudgetFilters { get; } = ["All", "Below 1,000", "1,000-3,000", "3,000-7,000", "Above 7,000"];
    public ObservableCollection<string> CapacityFilters { get; } = ["All", "1-2 guests", "3-4 guests", "5+ guests"];

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private string selectedStatusFilter = "All";

    [ObservableProperty]
    private string selectedRoomTypeFilter = "All";

    [ObservableProperty]
    private string selectedBudgetFilter = "All";

    [ObservableProperty]
    private string selectedCapacityFilter = "All";

    [ObservableProperty]
    private Room? selectedRoom;

    [ObservableProperty]
    private bool isRoomFormOpen;

    [ObservableProperty]
    private bool isDeleteConfirmationOpen;

    [ObservableProperty]
    private bool isEditing;

    [ObservableProperty]
    private string formTitle = "Add Room";

    [ObservableProperty]
    private string roomNumber = string.Empty;

    [ObservableProperty]
    private string roomType = string.Empty;

    [ObservableProperty]
    private decimal pricePerNight;

    [ObservableProperty]
    private int capacity = 1;

    [ObservableProperty]
    private string roomStatus = "Available";

    [ObservableProperty]
    private string description = string.Empty;

    [ObservableProperty]
    private string imagePath = string.Empty;

    [ObservableProperty]
    private bool hasRoomImage;

    [ObservableProperty]
    private string amenities = string.Empty;

    [ObservableProperty]
    private string bedType = string.Empty;

    [ObservableProperty]
    private decimal rating;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    public RoomsViewModel()
    {
        LoadRooms();
    }

    partial void OnSearchTextChanged(string value)
    {
        ApplyFilters();
    }

    partial void OnSelectedStatusFilterChanged(string value)
    {
        ApplyFilters();
    }

    partial void OnSelectedRoomTypeFilterChanged(string value)
    {
        ApplyFilters();
    }

    partial void OnSelectedBudgetFilterChanged(string value)
    {
        ApplyFilters();
    }

    partial void OnSelectedCapacityFilterChanged(string value)
    {
        ApplyFilters();
    }

    partial void OnImagePathChanged(string value)
    {
        HasRoomImage = !string.IsNullOrWhiteSpace(value);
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
        if (room is null)
        {
            return;
        }

        SelectedRoom = room;
        RoomNumber = room.RoomNumber;
        RoomType = room.RoomType;
        PricePerNight = room.PricePerNight;
        Capacity = room.Capacity;
        RoomStatus = room.Status;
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
        if (room is null)
        {
            return;
        }

        SelectedRoom = room;
        IsDeleteConfirmationOpen = true;
    }

    [RelayCommand]
    private void ConfirmDelete()
    {
        if (SelectedRoom is null)
        {
            return;
        }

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

        if (PricePerNight <= 0)
        {
            ErrorMessage = "Price per night must be greater than zero.";
            return;
        }

        if (Capacity <= 0)
        {
            ErrorMessage = "Capacity must be greater than zero.";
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

        if (IsEditing)
        {
            _roomRepository.UpdateRoom(room);
        }
        else
        {
            _roomRepository.AddRoom(room);
        }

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

    private void LoadRooms()
    {
        _allRooms = _roomRepository.GetAllRooms();
        LoadRoomTypeFilters();
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        string search = SearchText.Trim();

        IEnumerable<Room> filteredRooms = _allRooms;

        if (!string.IsNullOrWhiteSpace(search))
        {
            filteredRooms = filteredRooms.Where(room =>
                room.RoomNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                room.RoomType.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                room.Description.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        if (SelectedStatusFilter != "All")
        {
            filteredRooms = filteredRooms.Where(room => room.Status == SelectedStatusFilter);
        }

        if (SelectedRoomTypeFilter != "All")
        {
            filteredRooms = filteredRooms.Where(room => room.RoomType == SelectedRoomTypeFilter);
        }

        filteredRooms = SelectedBudgetFilter switch
        {
            "Below 1,000" => filteredRooms.Where(room => room.PricePerNight < 1000),
            "1,000-3,000" => filteredRooms.Where(room => room.PricePerNight >= 1000 && room.PricePerNight <= 3000),
            "3,000-7,000" => filteredRooms.Where(room => room.PricePerNight > 3000 && room.PricePerNight <= 7000),
            "Above 7,000" => filteredRooms.Where(room => room.PricePerNight > 7000),
            _ => filteredRooms
        };

        filteredRooms = SelectedCapacityFilter switch
        {
            "1-2 guests" => filteredRooms.Where(room => room.Capacity >= 1 && room.Capacity <= 2),
            "3-4 guests" => filteredRooms.Where(room => room.Capacity >= 3 && room.Capacity <= 4),
            "5+ guests" => filteredRooms.Where(room => room.Capacity >= 5),
            _ => filteredRooms
        };

        Rooms.Clear();
        foreach (Room room in filteredRooms)
        {
            Rooms.Add(room);
        }
    }

    [RelayCommand]
    private void RemovePhoto()
    {
        ImagePath = string.Empty;
    }

    public void SetRoomImage(string roomImagePath)
    {
        ImagePath = roomImagePath;
    }

    private void LoadRoomTypeFilters()
    {
        string currentSelection = SelectedRoomTypeFilter;
        RoomTypeFilters.Clear();
        RoomTypeFilters.Add("All");

        foreach (string roomType in _allRooms
                     .Select(room => room.RoomType)
                     .Where(roomType => !string.IsNullOrWhiteSpace(roomType))
                     .Distinct(StringComparer.OrdinalIgnoreCase)
                     .OrderBy(roomType => roomType))
        {
            RoomTypeFilters.Add(roomType);
        }

        SelectedRoomTypeFilter = RoomTypeFilters.Contains(currentSelection) ? currentSelection : "All";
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
