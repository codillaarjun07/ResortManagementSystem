using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using ResortManagementSystem.ViewModels;

namespace ResortManagementSystem.Views;

public partial class GuestsView : UserControl
{
    public GuestsView()
    {
        InitializeComponent();
        GuestsViewModel viewModel = new();
        viewModel.NavigationRequested += OnNavigationRequested;
        DataContext = viewModel;
    }

    private void QuickActionsButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.ContextMenu is null) return;
        button.ContextMenu.PlacementTarget = button;
        button.ContextMenu.IsOpen = true;
    }

    private void UploadGuestPhotoButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not GuestsViewModel viewModel) return;

        OpenFileDialog dialog = new()
        {
            Title = "Select Guest Photo",
            Filter = "Image Files (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png",
            Multiselect = false
        };
        if (dialog.ShowDialog() != true) return;

        string profileDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ResortManagementSystem",
            "GuestProfiles");
        Directory.CreateDirectory(profileDirectory);

        string extension = Path.GetExtension(dialog.FileName);
        string destination = Path.Combine(profileDirectory, $"guest-{Guid.NewGuid():N}{extension}");
        File.Copy(dialog.FileName, destination, true);
        viewModel.SetProfileImagePath(destination);
    }

    private void OnNavigationRequested(string target, int guestId)
    {
        Window? window = Window.GetWindow(this);
        object? mainViewModel = window?.DataContext;
        if (mainViewModel is null) return;

        string[] commandNames = target.Equals("Rental", StringComparison.OrdinalIgnoreCase)
            ? ["ShowRentalReservationsCommand", "ShowRentalsCommand", "ShowRentalCommand"]
            : ["ShowRoomReservationsCommand", "ShowRoomsCommand"];

        foreach (string commandName in commandNames)
        {
            object? commandValue = mainViewModel.GetType().GetProperty(commandName)?.GetValue(mainViewModel);
            if (commandValue is ICommand command && command.CanExecute(null))
            {
                command.Execute(null);
                return;
            }
        }
    }
}
