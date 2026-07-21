using System.Windows.Controls;
using ResortManagementSystem.ViewModels;

namespace ResortManagementSystem.Views;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
        DataContext = new DashboardViewModel();
    }
}
