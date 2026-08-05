using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ResortManagementSystem.Models;
using ResortManagementSystem.Services;

namespace ResortManagementSystem.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    // LANDING_LOGIN_PATCH_V1
    private readonly UserRepository _userRepository = new();
    private readonly AppSettingsRepository _appSettingsRepository = new();

    public event Action<User>? LoginSucceeded;

    [ObservableProperty]
    private string username = string.Empty;

    [ObservableProperty]
    private string password = string.Empty;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    [ObservableProperty]
    private string appLogoPath = string.Empty;

    [ObservableProperty]
    private bool hasAppLogo;

    [ObservableProperty]
    private string loginBackgroundPath = string.Empty;

    [ObservableProperty]
    private bool hasLoginBackground;

    [ObservableProperty]
    private bool isLoginModalOpen;

    public LoginViewModel()
    {
        AppLogoPath = _appSettingsRepository.GetAppLogoPath();
        HasAppLogo = !string.IsNullOrWhiteSpace(AppLogoPath) && File.Exists(AppLogoPath);

        string configuredBackground = _appSettingsRepository.GetLoginBackgroundPath();
        LoginBackgroundPath = ResolveBackgroundPath(configuredBackground);
        HasLoginBackground = !string.IsNullOrWhiteSpace(LoginBackgroundPath) && File.Exists(LoginBackgroundPath);
    }

    [RelayCommand]
    private void OpenLoginModal()
    {
        ErrorMessage = string.Empty;
        IsLoginModalOpen = true;
    }

    [RelayCommand]
    private void CloseLoginModal()
    {
        ErrorMessage = string.Empty;
        Password = string.Empty;
        IsLoginModalOpen = false;
    }

    [RelayCommand]
    private void Login()
    {
        ErrorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Username and password are required.";
            return;
        }

        User? user = _userRepository.GetByUsername(Username.Trim());
        if (user is null || user.Password != Password)
        {
            ErrorMessage = "Invalid username or password.";
            return;
        }

        LoginSucceeded?.Invoke(user);
    }

    private static string ResolveBackgroundPath(string configuredPath)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath) && File.Exists(configuredPath))
        {
            return configuredPath;
        }

        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string[] candidateFolders =
        [
            Path.Combine(localAppData, "ResortManagementSystem", "Branding"),
            Path.Combine(localAppData, "ResortManagementSystem", "RoomImages"),
            Path.Combine(localAppData, "ResortManagementSystem", "RentalImages")
        ];

        string[] allowedExtensions = [".jpg", ".jpeg", ".png", ".bmp"];

        foreach (string folder in candidateFolders)
        {
            if (!Directory.Exists(folder))
            {
                continue;
            }

            string? candidate = Directory
                .EnumerateFiles(folder)
                .Where(file => allowedExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault();

            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return candidate;
            }
        }

        return string.Empty;
    }
}
