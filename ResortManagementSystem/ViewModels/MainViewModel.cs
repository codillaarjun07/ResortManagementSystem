using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Threading;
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
    private readonly NotificationRepository _notificationRepository = new();
    private readonly GuestNotificationEmailService _emailService = new();
    private readonly DispatcherTimer _notificationTimer;
    private int _currentUserId;
    private bool _processingNotifications;

    public event Action? LogoutRequested;

    public ObservableCollection<AppNotification> Notifications { get; } = [];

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
    [ObservableProperty] private string loginBackgroundPath = string.Empty;
    [ObservableProperty] private bool hasLoginBackground;
    [ObservableProperty] private bool isDarkMode;
    [ObservableProperty] private bool isNotificationPanelOpen;
    [ObservableProperty] private int unreadNotificationCount;

    public string ThemeToggleText => IsDarkMode ? "Light mode" : "Dark mode";
    public string ThemeToggleIcon => IsDarkMode ? "☀" : "☾";
    public bool HasUnreadNotifications => UnreadNotificationCount > 0;
    public string NotificationBadgeText => UnreadNotificationCount > 99 ? "99+" : UnreadNotificationCount.ToString();
    public string NotificationsEmptyText => Notifications.Count == 0 ? "No notifications yet." : string.Empty;

    public MainViewModel() : this(null) { }

    public MainViewModel(User? currentUser)
    {
        InitializeThemeState();
        LoadAppLogo();
        LoadLoginBackground();

        if (currentUser is not null)
        {
            _currentUserId = currentUser.Id;
            ApplyCurrentUser(currentUser);
        }

        RefreshNotifications();
        _notificationTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };
        _notificationTimer.Tick += async (_, _) => await ProcessNotificationsAsync();
        _notificationTimer.Start();
    }

    partial void OnIsDarkModeChanged(bool value)
    {
        OnPropertyChanged(nameof(ThemeToggleText));
        OnPropertyChanged(nameof(ThemeToggleIcon));
    }

    partial void OnUnreadNotificationCountChanged(int value)
    {
        OnPropertyChanged(nameof(HasUnreadNotifications));
        OnPropertyChanged(nameof(NotificationBadgeText));
    }

    [RelayCommand] private void ToggleTheme() => IsDarkMode = ThemeService.Toggle();

    [RelayCommand]
    private void ToggleNotifications()
    {
        IsNotificationPanelOpen = !IsNotificationPanelOpen;
        if (IsNotificationPanelOpen) RefreshNotifications();
    }

    [RelayCommand]
    private void MarkNotificationRead(AppNotification? notification)
    {
        if (notification is null) return;
        _notificationRepository.MarkRead(notification.Id);
        RefreshNotifications();
    }

    [RelayCommand]
    private void MarkAllNotificationsRead()
    {
        _notificationRepository.MarkAllRead();
        RefreshNotifications();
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


    // RENTALS_AMENITIES_MODULE_V1
    [RelayCommand]
    private void ShowRentals()
    {
        SelectedMenu = "Rentals & Amenities";
        CurrentPageTitle = "Rentals & Amenities";
        CurrentView = new RentalsView();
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
        // INTEGRATED_ROOM_RENTAL_RESERVATIONS_V1:show-bookings-route
        SelectedMenu = "Rooms";
        CurrentPageTitle = "Room Reservations";
        CurrentView = new RoomsView(1);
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
        CurrentView = new SettingsView(RefreshBranding);
    }

    [RelayCommand]
    private void Logout()
    {
        _notificationTimer.Stop();
        LogoutRequested?.Invoke();
    }

    private async Task ProcessNotificationsAsync()
    {
        if (_processingNotifications) return;
        _processingNotifications = true;
        try
        {
            RefreshNotifications();
            await _emailService.ProcessPendingAsync();
        }
        catch
        {
            // Network or SMTP failures remain in the outbox for retry.
        }
        finally
        {
            _processingNotifications = false;
        }
    }

    private void RefreshNotifications()
    {
        try
        {
            Notifications.Clear();
            foreach (AppNotification item in _notificationRepository.GetRecent()) Notifications.Add(item);
            UnreadNotificationCount = _notificationRepository.GetUnreadCount();
            OnPropertyChanged(nameof(NotificationsEmptyText));
        }
        catch
        {
            Notifications.Clear();
            UnreadNotificationCount = 0;
            OnPropertyChanged(nameof(NotificationsEmptyText));
        }
    }

    private void InitializeThemeState() => IsDarkMode = ThemeService.IsDarkMode;

    private void RefreshCurrentUser()
    {
        if (_currentUserId <= 0) return;
        User? currentUser = _userRepository.GetAllUsers().FirstOrDefault(user => user.Id == _currentUserId);
        if (currentUser is not null) ApplyCurrentUser(currentUser);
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


    private void RefreshBranding()
    {
        LoadAppLogo();
        LoadLoginBackground();
    }

    private void LoadAppLogo()
    {
        string logoPath = _appSettingsRepository.GetAppLogoPath();
        AppLogoPath = File.Exists(logoPath) ? logoPath : string.Empty;
        HasAppLogo = !string.IsNullOrWhiteSpace(AppLogoPath);
    }

    private void LoadLoginBackground()
    {
        string backgroundPath = _appSettingsRepository.GetLoginBackgroundPath();
        LoginBackgroundPath = File.Exists(backgroundPath) ? backgroundPath : string.Empty;
        HasLoginBackground = !string.IsNullOrWhiteSpace(LoginBackgroundPath);
    }
}
