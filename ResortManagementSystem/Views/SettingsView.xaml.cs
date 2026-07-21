using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using ResortManagementSystem.Services;
using ResortManagementSystem.ViewModels;

namespace ResortManagementSystem.Views;

public partial class SettingsView : UserControl
{
    private readonly AppLogoService _appLogoService = new();

    public SettingsView()
        : this(null)
    {
    }

    public SettingsView(Action? logoChanged)
    {
        InitializeComponent();
        DataContext = new SettingsViewModel(logoChanged);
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

        bool? result = dialog.ShowDialog();
        if (result != true)
        {
            return;
        }

        string copiedLogoPath = _appLogoService.SaveLogo(dialog.FileName);
        viewModel.SetLogoPath(copiedLogoPath);
    }
}
