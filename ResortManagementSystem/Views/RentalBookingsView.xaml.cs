using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ResortManagementSystem.ViewModels;

namespace ResortManagementSystem.Views;

public partial class RentalBookingsView : UserControl
{
    public RentalBookingsView()
    {
        InitializeComponent();
        DataContext = new RentalBookingsViewModel();
    }

    private void CreateFromAssetButton_Click(object sender, RoutedEventArgs e)
    {
        DependencyObject? current = this;
        while (current is not null)
        {
            if (current is TabControl tabControl)
            {
                tabControl.SelectedIndex = 0;
                return;
            }
            current = VisualTreeHelper.GetParent(current);
        }
    }
}
