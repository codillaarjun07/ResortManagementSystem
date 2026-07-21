using System.Windows;
using ResortManagementSystem.Models;
using ResortManagementSystem.ViewModels;

namespace ResortManagementSystem.Views;

public partial class LoginWindow : Window
{
    private readonly LoginViewModel _viewModel = new();

    public LoginWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
        _viewModel.LoginSucceeded += OnLoginSucceeded;
    }

    private void PasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (!ShowPasswordCheckBox.IsChecked.GetValueOrDefault())
        {
            _viewModel.Password = PasswordInput.Password;
        }
    }

    private void ShowPasswordCheckBox_Checked(object sender, RoutedEventArgs e)
    {
        VisiblePasswordInput.Text = PasswordInput.Password;
        VisiblePasswordInput.Visibility = Visibility.Visible;
        PasswordInput.Visibility = Visibility.Collapsed;
    }

    private void ShowPasswordCheckBox_Unchecked(object sender, RoutedEventArgs e)
    {
        PasswordInput.Password = VisiblePasswordInput.Text;
        PasswordInput.Visibility = Visibility.Visible;
        VisiblePasswordInput.Visibility = Visibility.Collapsed;
    }

    private void OnLoginSucceeded(User user)
    {
        MainWindow mainWindow = new(user);
        mainWindow.Show();
        Close();
    }
}
