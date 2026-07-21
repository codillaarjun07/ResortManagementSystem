using System.Windows.Controls;
using ResortManagementSystem.ViewModels;

namespace ResortManagementSystem.Views;

public partial class PaymentsView : UserControl
{
    public PaymentsView()
    {
        InitializeComponent();
        DataContext = new PaymentsViewModel();
    }
}
