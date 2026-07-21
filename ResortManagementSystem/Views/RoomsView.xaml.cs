using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using ResortManagementSystem.Services;
using ResortManagementSystem.ViewModels;

namespace ResortManagementSystem.Views;

public partial class RoomsView : UserControl
{
    private readonly RoomImageService _roomImageService = new();

    public RoomsView()
    {
        InitializeComponent();
        DataContext = new RoomsViewModel();
    }

    private void UploadRoomPhotoButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not RoomsViewModel viewModel)
        {
            return;
        }

        OpenFileDialog dialog = new()
        {
            Title = "Select Room Photo",
            Filter = "Image Files (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png",
            Multiselect = false
        };

        bool? result = dialog.ShowDialog();
        if (result != true)
        {
            return;
        }

        string copiedImagePath = _roomImageService.SaveRoomImage(dialog.FileName);
        viewModel.SetRoomImage(copiedImagePath);
    }
}
