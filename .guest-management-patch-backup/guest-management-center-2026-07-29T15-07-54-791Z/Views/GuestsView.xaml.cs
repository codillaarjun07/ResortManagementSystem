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
        DataContext = new GuestsViewModel();
    }

    private void UpdateProfilePhotoButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not GuestsViewModel viewModel || viewModel.ProfileGuest is null)
        {
            return;
        }

        OpenFileDialog dialog = new()
        {
            Title = "Select Guest Photo",
            Filter = "Image Files (*.jpg;*.jpeg;*.png;*.webp;*.bmp)|*.jpg;*.jpeg;*.png;*.webp;*.bmp",
            Multiselect = false
        };

        if (dialog.ShowDialog() == true)
        {
            viewModel.SetProfilePhotoPreview(dialog.FileName);
        }
    }

    private void ProfileOverlay_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is GuestsViewModel viewModel && viewModel.CloseProfileCommand.CanExecute(null))
        {
            viewModel.CloseProfileCommand.Execute(null);
            e.Handled = true;
        }
    }
}
