using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using ResortManagementSystem.Models;
using ResortManagementSystem.Services;
using ResortManagementSystem.ViewModels;

namespace ResortManagementSystem.Views;

public partial class RentalsView : UserControl
{
    private readonly RentalAssetImageService _imageService = new();

    // INTEGRATED_ROOM_RENTAL_RESERVATIONS_V1:RentalsView-constructor
    public RentalsView()
        : this(0)
    {
    }

    public RentalsView(int initialTab)
    {
        InitializeComponent();
        RentalsViewModel viewModel = new();
        viewModel.SelectedWorkspaceTab = initialTab == 1 ? 1 : 0;
        DataContext = viewModel;
    }

    private void UploadRentalPhotoButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not RentalsViewModel viewModel) return;

        OpenFileDialog dialog = new()
        {
            Title = "Select Rental Asset Photo",
            Filter = "Image Files (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png",
            Multiselect = false
        };

        if (dialog.ShowDialog() != true) return;

        try
        {
            viewModel.SetAssetImage(_imageService.SaveImage(dialog.FileName));
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Rental Asset Photo", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RentalCard_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source) return;

        DependencyObject? current = source;
        while (current is not null)
        {
            if (current is ButtonBase) return;
            current = VisualTreeHelper.GetParent(current);
        }

        if (sender is not Border card || card.DataContext is not RentalAsset asset) return;
        if (DataContext is not RentalsViewModel viewModel) return;

        if (viewModel.OpenQuickActionsCommand.CanExecute(asset))
        {
            viewModel.OpenQuickActionsCommand.Execute(asset);
            e.Handled = true;
        }
    }
}
