using System.Windows.Controls;
using ResortManagementSystem.ViewModels;

namespace ResortManagementSystem.Views;

public partial class GuestsView : UserControl
{
    public GuestsView()
    {
        InitializeComponent();
        DataContext = new GuestsViewModel();
    }
}
