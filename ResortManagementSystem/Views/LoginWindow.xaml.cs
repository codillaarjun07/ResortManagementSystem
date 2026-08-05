using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using ResortManagementSystem.Models;
using ResortManagementSystem.ViewModels;

namespace ResortManagementSystem.Views;

public partial class LoginWindow : Window
{
    // LANDING_LOGIN_PATCH_V1
    private readonly LoginViewModel _viewModel = new();

    public LoginWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
        _viewModel.LoginSucceeded += OnLoginSucceeded;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        MaxWidth = SystemParameters.WorkArea.Width;
        MaxHeight = SystemParameters.WorkArea.Height;
    }

    private void OpenLoginButton_Click(object sender, RoutedEventArgs e)
    {
        UsernameInput.Focus();
        AnimateLoginModal();
    }

    private void CloseLoginButton_Click(object sender, RoutedEventArgs e)
    {
        PasswordInput.Clear();
        VisiblePasswordInput.Clear();
        ShowPasswordCheckBox.IsChecked = false;
    }

    private void AnimateLoginModal()
    {
        LoginModalCard.Opacity = 0;
        LoginModalScale.ScaleX = 0.96;
        LoginModalScale.ScaleY = 0.96;

        DoubleAnimation fade = new(0, 1, TimeSpan.FromMilliseconds(180));
        DoubleAnimation scale = new(0.96, 1, TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        LoginModalCard.BeginAnimation(OpacityProperty, fade);
        LoginModalScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, scale);
        LoginModalScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, scale);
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
        VisiblePasswordInput.Focus();
        VisiblePasswordInput.CaretIndex = VisiblePasswordInput.Text.Length;
    }

    private void ShowPasswordCheckBox_Unchecked(object sender, RoutedEventArgs e)
    {
        PasswordInput.Password = VisiblePasswordInput.Text;
        PasswordInput.Visibility = Visibility.Visible;
        VisiblePasswordInput.Visibility = Visibility.Collapsed;
        PasswordInput.Focus();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _viewModel.IsLoginModalOpen)
        {
            _viewModel.CloseLoginModalCommand.Execute(null);
            PasswordInput.Clear();
            VisiblePasswordInput.Clear();
            ShowPasswordCheckBox.IsChecked = false;
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Enter && _viewModel.IsLoginModalOpen && _viewModel.LoginCommand.CanExecute(null))
        {
            _viewModel.LoginCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        if (e.ClickCount == 2)
        {
            ToggleWindowState();
            return;
        }

        if (WindowState == WindowState.Normal)
        {
            DragMove();
        }
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void ToggleMaximizeButton_Click(object sender, RoutedEventArgs e)
    {
        ToggleWindowState();
    }

    private void ToggleWindowState()
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private void CloseWindowButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnLoginSucceeded(User user)
    {
        MainWindow mainWindow = new(user);
        mainWindow.Show();
        Close();
    }
}
