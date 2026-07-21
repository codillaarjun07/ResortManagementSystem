namespace ResortManagementSystem.Models;

public class User : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Role { get; set; } = "Staff";
    public string ProfileImagePath { get; set; } = string.Empty;

    public string Initials
    {
        get
        {
            string first = string.IsNullOrWhiteSpace(FirstName) ? string.Empty : FirstName[..1];
            string last = string.IsNullOrWhiteSpace(LastName) ? string.Empty : LastName[..1];
            string initials = $"{first}{last}".ToUpperInvariant();
            return string.IsNullOrWhiteSpace(initials) && !string.IsNullOrWhiteSpace(Username)
                ? Username[..1].ToUpperInvariant()
                : initials;
        }
    }

    public bool HasProfileImage => !string.IsNullOrWhiteSpace(ProfileImagePath);

    private bool isPasswordVisible;

    public bool IsPasswordVisible
    {
        get => isPasswordVisible;
        set
        {
            if (SetProperty(ref isPasswordVisible, value))
            {
                OnPropertyChanged(nameof(DisplayPassword));
                OnPropertyChanged(nameof(PasswordRevealButtonText));
            }
        }
    }

    public string DisplayPassword => IsPasswordVisible ? Password : new string('*', Password.Length);

    public string PasswordRevealButtonText => IsPasswordVisible ? "Hide" : "Reveal";
}
