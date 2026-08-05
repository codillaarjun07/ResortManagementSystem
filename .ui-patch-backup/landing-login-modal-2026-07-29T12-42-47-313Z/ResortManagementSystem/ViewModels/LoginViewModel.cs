using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ResortManagementSystem.Models;
using ResortManagementSystem.Services;

namespace ResortManagementSystem.ViewModels;

public partial class LoginViewModel : ObservableObject
{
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

    public LoginViewModel()
    {
        AppLogoPath = _appSettingsRepository.GetAppLogoPath();
        HasAppLogo = !string.IsNullOrWhiteSpace(AppLogoPath) && File.Exists(AppLogoPath);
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

        User? user = _userRepository.GetByUsername(Username);
        if (user is null || user.Password != Password)
        {
            ErrorMessage = "Invalid username or password.";
            return;
        }

        LoginSucceeded?.Invoke(user);
    }
}
