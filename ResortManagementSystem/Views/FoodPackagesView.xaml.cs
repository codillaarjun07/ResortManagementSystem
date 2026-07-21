using System.Windows.Controls;
using ResortManagementSystem.ViewModels;

namespace ResortManagementSystem.Views;

public partial class FoodPackagesView : UserControl
{
    public FoodPackagesView()
    {
        InitializeComponent();
        DataContext = new FoodPackagesViewModel();
    }
}
