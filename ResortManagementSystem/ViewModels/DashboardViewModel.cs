using CommunityToolkit.Mvvm.ComponentModel;
using ResortManagementSystem.Services;

namespace ResortManagementSystem.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly DashboardRepository _dashboardRepository = new();

    [ObservableProperty]
    private int availableRooms;

    [ObservableProperty]
    private int occupiedRooms;

    [ObservableProperty]
    private int pendingReservations;

    [ObservableProperty]
    private int todayCheckIns;

    [ObservableProperty]
    private string totalRevenue = "P0.00";

    public DashboardViewModel()
    {
        LoadDashboard();
    }

    private void LoadDashboard()
    {
        AvailableRooms = _dashboardRepository.GetRoomCountByStatus("Available");
        OccupiedRooms = _dashboardRepository.GetRoomCountByStatus("Occupied");
        PendingReservations = _dashboardRepository.GetPendingReservationsCount();
        TodayCheckIns = _dashboardRepository.GetTodayCheckInsCount();
        TotalRevenue = $"P{_dashboardRepository.GetTotalRevenue():N2}";
    }
}
