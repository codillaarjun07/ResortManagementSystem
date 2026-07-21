using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using ResortManagementSystem.Services;
using ResortManagementSystem.ViewModels;

namespace ResortManagementSystem.Views;

public partial class UsersView : UserControl
{
    private readonly ProfileImageService _profileImageService = new();

    public UsersView()
        : this(0, null)
    {
    }

    public UsersView(int currentUserId, Action? currentUserUpdated)
    {
        InitializeComponent();
        DataContext = new UsersViewModel(currentUserId, currentUserUpdated);
    }

    private void UploadPhotoButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not UsersViewModel viewModel)
        {
            return;
        }

        OpenFileDialog dialog = new()
        {
            Title = "Select Profile Photo",
            Filter = "Image Files (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png",
            Multiselect = false
        };

        bool? result = dialog.ShowDialog();
        if (result != true)
        {
            return;
        }

        string copiedImagePath = _profileImageService.SaveProfileImage(dialog.FileName);
        viewModel.SetProfileImage(copiedImagePath);
    }
}
