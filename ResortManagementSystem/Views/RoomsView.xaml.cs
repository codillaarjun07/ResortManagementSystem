using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using ResortManagementSystem.Models;
using ResortManagementSystem.Services;
using ResortManagementSystem.ViewModels;

namespace ResortManagementSystem.Views;

public partial class RoomsView : UserControl
{
    private readonly RoomImageService _roomImageService = new();

    // INTEGRATED_ROOM_RENTAL_RESERVATIONS_V1:RoomsView-constructor
    public RoomsView()
        : this(0)
    {
    }

    public RoomsView(int initialTab)
    {
        InitializeComponent();
        RoomsViewModel viewModel = new();
        viewModel.SelectedWorkspaceTab = initialTab == 1 ? 1 : 0;
        DataContext = viewModel;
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

    // ROOM_CLICK_OCCUPANCY_PATCH_V1
    private void RoomCard_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source)
        {
            return;
        }

        // Do not open the occupancy modal when Edit/Delete/other buttons are clicked.
        DependencyObject? current = source;
        while (current is not null)
        {
            if (current is ButtonBase)
            {
                return;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        if (sender is not Border card || card.DataContext is not Room room)
        {
            return;
        }

        if (DataContext is not RoomsViewModel viewModel)
        {
            return;
        }

        if (viewModel.OpenOccupancyCommand.CanExecute(room))
        {
            viewModel.OpenOccupancyCommand.Execute(room);
            e.Handled = true;
        }
    }
}
