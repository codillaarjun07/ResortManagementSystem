using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using ResortManagementSystem.Services;
using ResortManagementSystem.ViewModels;

namespace ResortManagementSystem.Views;

public partial class SettingsView : UserControl
{
    private readonly AppLogoService _appLogoService = new();
    private readonly BrandingImageService _brandingImageService = new(); // LANDING_LOGIN_PATCH_V1

    public SettingsView()
        : this(null)
    {
    }

    public SettingsView(Action? logoChanged)
    {
        InitializeComponent();
        SettingsViewModel viewModel = new(logoChanged);
        DataContext = viewModel;
        MySqlPasswordInput.Password = viewModel.MySqlPassword;
        SmtpPasswordInput.Password = viewModel.SmtpPassword;
    }

    private void UploadLogoButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel viewModel)
        {
            return;
        }

        OpenFileDialog dialog = new()
        {
            Title = "Select App Logo",
            Filter = "Image Files (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png",
            Multiselect = false
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        string copiedLogoPath = _appLogoService.SaveLogo(dialog.FileName);
        viewModel.SetLogoPath(copiedLogoPath);
    }
    private void UploadLoginBackgroundButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel viewModel)
        {
            return;
        }

        OpenFileDialog dialog = new()
        {
            Title = "Select Login Background",
            Filter = "Image Files (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp",
            Multiselect = false
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            string copiedPath = _brandingImageService.SaveLoginBackground(dialog.FileName);
            viewModel.SetLoginBackgroundPath(copiedPath);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Login Background", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }


    private void MySqlPasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel viewModel && sender is PasswordBox passwordBox)
        {
            viewModel.SetMySqlPassword(passwordBox.Password);
        }
    }

    private void SmtpPasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel viewModel && sender is PasswordBox passwordBox)
        {
            viewModel.SetSmtpPassword(passwordBox.Password);
        }
    }

    private async void CreateBackupButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel viewModel)
        {
            return;
        }

        SaveFileDialog dialog = new()
        {
            Title = "Create Database Backup",
            FileName = viewModel.BackupDefaultFileName,
            DefaultExt = viewModel.BackupExtension,
            Filter = viewModel.BackupFilter,
            AddExtension = true,
            OverwritePrompt = true
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        await viewModel.CreateBackupAsync(dialog.FileName);
    }
}
