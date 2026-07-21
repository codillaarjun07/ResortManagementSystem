using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ResortManagementSystem.Services;

namespace ResortManagementSystem.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly AppSettingsRepository _appSettingsRepository = new();
    private readonly Action? _logoChanged;

    [ObservableProperty]
    private string appLogoPath = string.Empty;

    [ObservableProperty]
    private bool hasAppLogo;

    [ObservableProperty]
    private string statusMessage = string.Empty;

    public SettingsViewModel()
        : this(null)
    {
    }

    public SettingsViewModel(Action? logoChanged)
    {
        _logoChanged = logoChanged;
        LoadSettings();
    }

    partial void OnAppLogoPathChanged(string value)
    {
        HasAppLogo = !string.IsNullOrWhiteSpace(value) && File.Exists(value);
    }

    [RelayCommand]
    private void SaveSettings()
    {
        _appSettingsRepository.SetAppLogoPath(AppLogoPath);
        StatusMessage = "Branding settings saved.";
        _logoChanged?.Invoke();
    }

    [RelayCommand]
    private void RemoveLogo()
    {
        AppLogoPath = string.Empty;
        _appSettingsRepository.RemoveAppLogo();
        StatusMessage = "Logo removed.";
        _logoChanged?.Invoke();
    }

    public void SetLogoPath(string logoPath)
    {
        AppLogoPath = logoPath;
        StatusMessage = "Logo ready to save.";
    }

    private void LoadSettings()
    {
        string logoPath = _appSettingsRepository.GetAppLogoPath();
        AppLogoPath = File.Exists(logoPath) ? logoPath : string.Empty;
    }
}
