using System.Windows;
using ResortManagementSystem.Models;
using ResortManagementSystem.ViewModels;
using ResortManagementSystem.Views;

namespace ResortManagementSystem;

public partial class MainWindow : Window
{
    public MainWindow()
        : this(null)
    {
    }

    public MainWindow(User? currentUser)
    {
        InitializeComponent();
        MainViewModel viewModel = new(currentUser);
        viewModel.LogoutRequested += OnLogoutRequested;
        DataContext = viewModel;
    }

    private void OnLogoutRequested()
    {
        LoginWindow loginWindow = new();
        loginWindow.Show();
        Close();
    }
}
