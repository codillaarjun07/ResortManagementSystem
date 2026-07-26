using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ResortManagementSystem.Models;
using ResortManagementSystem.Services;
using ResortManagementSystem.Views;

namespace ResortManagementSystem.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly UserRepository _userRepository = new();
    private readonly AppSettingsRepository _appSettingsRepository = new();
    private int _currentUserId;

    public event Action? LogoutRequested;

    [ObservableProperty] private string currentPageTitle = "Dashboard";
    [ObservableProperty] private string selectedMenu = "Dashboard";
    [ObservableProperty] private object currentView = new DashboardView();
    [ObservableProperty] private string adminName = "Admin";
    [ObservableProperty] private string adminRole = "Administrator";
    [ObservableProperty] private string currentUsername = "Admin";
    [ObservableProperty] private string currentUserRole = "Administrator";
    [ObservableProperty] private string currentUserProfileImagePath = string.Empty;
    [ObservableProperty] private string currentUserInitials = "A";
    [ObservableProperty] private bool hasCurrentUserImage;
    [ObservableProperty] private string appLogoPath = string.Empty;
    [ObservableProperty] private bool hasAppLogo;
    [ObservableProperty] private bool isDarkMode;

    public string ThemeToggleText => IsDarkMode ? "Light mode" : "Dark mode";
    public string ThemeToggleIcon => IsDarkMode ? "☀" : "☾";

    public MainViewModel()
    {
        InitializeThemeState();
        LoadAppLogo();
    }

    public MainViewModel(User? currentUser)
    {
        InitializeThemeState();
        LoadAppLogo();

        if (currentUser is null)
        {
            return;
        }

        _currentUserId = currentUser.Id;
        ApplyCurrentUser(currentUser);
    }

    partial void OnIsDarkModeChanged(bool value)
    {
        OnPropertyChanged(nameof(ThemeToggleText));
        OnPropertyChanged(nameof(ThemeToggleIcon));
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        IsDarkMode = ThemeService.Toggle();
    }

    [RelayCommand]
    private void ShowDashboard()
    {
        SelectedMenu = "Dashboard";
        CurrentPageTitle = "Dashboard";
        CurrentView = new DashboardView();
    }

    [RelayCommand]
    private void ShowRooms()
    {
        SelectedMenu = "Rooms";
        CurrentPageTitle = "Rooms";
        CurrentView = new RoomsView();
    }

    [RelayCommand]
    private void ShowGuests()
    {
        SelectedMenu = "Guests";
        CurrentPageTitle = "Guests";
        CurrentView = new GuestsView();
    }

    [RelayCommand]
    private void ShowBookings()
    {
        SelectedMenu = "Reservations";
        CurrentPageTitle = "Reservations";
        CurrentView = new BookingsView();
    }

    [RelayCommand]
    private void ShowPayments()
    {
        SelectedMenu = "Payments";
        CurrentPageTitle = "Payments";
        CurrentView = new PaymentsView();
    }

    [RelayCommand]
    private void ShowFoodPackages()
    {
        SelectedMenu = "Food Packages";
        CurrentPageTitle = "Food Packages";
        CurrentView = new FoodPackagesView();
    }

    [RelayCommand]
    private void ShowUsers()
    {
        SelectedMenu = "Users";
        CurrentPageTitle = "Users";
        CurrentView = new UsersView(_currentUserId, RefreshCurrentUser);
    }

    [RelayCommand]
    private void ShowSettings()
    {
        SelectedMenu = "Settings";
        CurrentPageTitle = "Settings";
        CurrentView = new SettingsView(LoadAppLogo);
    }

    [RelayCommand]
    private void Logout()
    {
        LogoutRequested?.Invoke();
    }

    private void InitializeThemeState()
    {
        IsDarkMode = ThemeService.IsDarkMode;
    }

    private void RefreshCurrentUser()
    {
        if (_currentUserId <= 0)
        {
            return;
        }

        User? currentUser = _userRepository.GetAllUsers().FirstOrDefault(user => user.Id == _currentUserId);
        if (currentUser is not null)
        {
            ApplyCurrentUser(currentUser);
        }
    }

    private void ApplyCurrentUser(User currentUser)
    {
        CurrentUsername = string.IsNullOrWhiteSpace(currentUser.Username) ? "Admin" : currentUser.Username;
        CurrentUserRole = currentUser.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase)
            ? "Administrator"
            : currentUser.Role;
        CurrentUserProfileImagePath = currentUser.ProfileImagePath;
        HasCurrentUserImage = currentUser.HasProfileImage;
        CurrentUserInitials = string.IsNullOrWhiteSpace(currentUser.Initials) ? "A" : currentUser.Initials;

        AdminName = CurrentUsername;
        AdminRole = CurrentUserRole;
    }

    private void LoadAppLogo()
    {
        string logoPath = _appSettingsRepository.GetAppLogoPath();
        AppLogoPath = File.Exists(logoPath) ? logoPath : string.Empty;
        HasAppLogo = !string.IsNullOrWhiteSpace(AppLogoPath);
    }
}
