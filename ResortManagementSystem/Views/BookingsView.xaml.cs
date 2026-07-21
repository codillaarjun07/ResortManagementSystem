using System.Windows.Controls;
using ResortManagementSystem.ViewModels;

namespace ResortManagementSystem.Views;

public partial class BookingsView : UserControl
{
    public BookingsView()
    {
        InitializeComponent();
        DataContext = new BookingsViewModel();
    }
}
