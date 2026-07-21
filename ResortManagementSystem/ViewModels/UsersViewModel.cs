using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ResortManagementSystem.Models;
using ResortManagementSystem.Services;

namespace ResortManagementSystem.ViewModels;

public partial class UsersViewModel : ObservableObject
{
    private readonly UserRepository _userRepository = new();
    private readonly int _currentUserId;
    private readonly Action? _currentUserUpdated;
    private List<User> _allUsers = [];

    public ObservableCollection<User> Users { get; } = [];
    public ObservableCollection<string> Roles { get; } = ["Admin", "Staff"];

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private User? selectedUser;

    [ObservableProperty]
    private bool isUserFormOpen;

    [ObservableProperty]
    private bool isDeleteConfirmationOpen;

    [ObservableProperty]
    private bool isEditing;

    [ObservableProperty]
    private string formTitle = "Add User";

    [ObservableProperty]
    private string firstName = string.Empty;

    [ObservableProperty]
    private string lastName = string.Empty;

    [ObservableProperty]
    private string userName = string.Empty;

    [ObservableProperty]
    private string password = string.Empty;

    [ObservableProperty]
    private string role = "Staff";

    [ObservableProperty]
    private string profileImagePath = string.Empty;

    [ObservableProperty]
    private bool hasProfileImage;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    public UsersViewModel()
        : this(0, null)
    {
    }

    public UsersViewModel(int currentUserId, Action? currentUserUpdated)
    {
        _currentUserId = currentUserId;
        _currentUserUpdated = currentUserUpdated;
        LoadUsers();
    }

    public string PreviewInitials
    {
        get
        {
            string first = string.IsNullOrWhiteSpace(FirstName) ? string.Empty : FirstName[..1];
            string last = string.IsNullOrWhiteSpace(LastName) ? string.Empty : LastName[..1];
            string initials = $"{first}{last}".ToUpperInvariant();
            return string.IsNullOrWhiteSpace(initials) && !string.IsNullOrWhiteSpace(UserName)
                ? UserName[..1].ToUpperInvariant()
                : initials;
        }
    }

    partial void OnSearchTextChanged(string value)
    {
        ApplyFilters();
    }

    partial void OnFirstNameChanged(string value)
    {
        OnPropertyChanged(nameof(PreviewInitials));
    }

    partial void OnLastNameChanged(string value)
    {
        OnPropertyChanged(nameof(PreviewInitials));
    }

    partial void OnUserNameChanged(string value)
    {
        OnPropertyChanged(nameof(PreviewInitials));
    }

    partial void OnProfileImagePathChanged(string value)
    {
        HasProfileImage = !string.IsNullOrWhiteSpace(value);
    }

    [RelayCommand]
    private void AddUser()
    {
        ClearForm();
        IsEditing = false;
        FormTitle = "Add User";
        IsUserFormOpen = true;
    }

    [RelayCommand]
    private void EditUser(User? user)
    {
        if (user is null)
        {
            return;
        }

        SelectedUser = user;
        FirstName = user.FirstName;
        LastName = user.LastName;
        UserName = user.Username;
        Password = user.Password;
        Role = user.Role;
        ProfileImagePath = user.ProfileImagePath;
        ErrorMessage = string.Empty;
        IsEditing = true;
        FormTitle = "Edit User";
        IsUserFormOpen = true;
    }

    [RelayCommand]
    private void DeleteUser(User? user)
    {
        if (user is null)
        {
            return;
        }

        ErrorMessage = string.Empty;
        SelectedUser = user;
        IsDeleteConfirmationOpen = true;
    }

    [RelayCommand]
    private void ConfirmDelete()
    {
        if (SelectedUser is null)
        {
            return;
        }

        if (SelectedUser.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase) &&
            _userRepository.GetAdminCount() <= 1)
        {
            ErrorMessage = "This user is the last Admin account and cannot be deleted.";
            IsDeleteConfirmationOpen = false;
            return;
        }

        _userRepository.DeleteUser(SelectedUser.Id);
        IsDeleteConfirmationOpen = false;
        SelectedUser = null;
        ErrorMessage = string.Empty;
        LoadUsers();
    }

    [RelayCommand]
    private void Save()
    {
        ErrorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(FirstName))
        {
            ErrorMessage = "First name is required.";
            return;
        }

        if (string.IsNullOrWhiteSpace(LastName))
        {
            ErrorMessage = "Last name is required.";
            return;
        }

        if (string.IsNullOrWhiteSpace(UserName))
        {
            ErrorMessage = "Username is required.";
            return;
        }

        if (string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Password is required.";
            return;
        }

        if (string.IsNullOrWhiteSpace(Role))
        {
            ErrorMessage = "Role is required.";
            return;
        }

        int ignoredUserId = IsEditing ? SelectedUser?.Id ?? 0 : 0;
        if (_userRepository.IsUsernameTaken(UserName, ignoredUserId))
        {
            ErrorMessage = "Username already exists. Please choose another username.";
            return;
        }

        User user = new()
        {
            Id = SelectedUser?.Id ?? 0,
            FirstName = FirstName,
            LastName = LastName,
            Username = UserName,
            Password = Password,
            Role = Role,
            ProfileImagePath = ProfileImagePath
        };

        if (IsEditing)
        {
            _userRepository.UpdateUser(user);
            if (user.Id == _currentUserId)
            {
                _currentUserUpdated?.Invoke();
            }
        }
        else
        {
            _userRepository.AddUser(user);
        }

        IsUserFormOpen = false;
        LoadUsers();
    }

    [RelayCommand]
    private void Cancel()
    {
        IsUserFormOpen = false;
        IsDeleteConfirmationOpen = false;
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private void TogglePasswordVisibility(User? user)
    {
        if (user is null)
        {
            return;
        }

        user.IsPasswordVisible = !user.IsPasswordVisible;
    }

    [RelayCommand]
    private void RemovePhoto()
    {
        ProfileImagePath = string.Empty;
    }

    public void SetProfileImage(string imagePath)
    {
        ProfileImagePath = imagePath;
    }

    private void LoadUsers()
    {
        _allUsers = _userRepository.GetAllUsers();
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        string search = SearchText.Trim();
        IEnumerable<User> filteredUsers = _allUsers;

        if (!string.IsNullOrWhiteSpace(search))
        {
            filteredUsers = filteredUsers.Where(user =>
                user.Id.ToString().Contains(search, StringComparison.OrdinalIgnoreCase) ||
                user.FirstName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                user.LastName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                user.Username.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                user.Role.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        Users.Clear();
        foreach (User user in filteredUsers)
        {
            Users.Add(user);
        }
    }

    private void ClearForm()
    {
        SelectedUser = null;
        FirstName = string.Empty;
        LastName = string.Empty;
        UserName = string.Empty;
        Password = string.Empty;
        Role = "Staff";
        ProfileImagePath = string.Empty;
        ErrorMessage = string.Empty;
        OnPropertyChanged(nameof(PreviewInitials));
    }
}
