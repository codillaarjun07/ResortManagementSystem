using System.IO;

namespace ResortManagementSystem.Services;

public sealed class GuestAvatarService
{
    private static readonly HashSet<string> AllowedExtensions =
        [".jpg", ".jpeg", ".png", ".webp", ".bmp"];

    private readonly string _avatarFolder;

    public GuestAvatarService()
    {
        _avatarFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ResortManagementSystem",
            "GuestAvatars");

        Directory.CreateDirectory(_avatarFolder);
    }

    public static bool IsSupportedImage(string filePath)
    {
        string extension = Path.GetExtension(filePath).ToLowerInvariant();
        return AllowedExtensions.Contains(extension);
    }

    public string SaveAvatar(string sourcePath, int guestId, string currentAvatarPath)
    {
        if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
        {
            throw new FileNotFoundException("The selected image could not be found.", sourcePath);
        }

        if (!IsSupportedImage(sourcePath))
        {
            throw new InvalidOperationException("Select a JPG, JPEG, PNG, WEBP, or BMP image.");
        }

        string extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        string destinationPath = Path.Combine(
            _avatarFolder,
            $"guest_{guestId}_{DateTime.Now:yyyyMMddHHmmssfff}{extension}");

        File.Copy(sourcePath, destinationPath, true);

        if (!string.Equals(currentAvatarPath, destinationPath, StringComparison.OrdinalIgnoreCase))
        {
            DeleteManagedAvatar(currentAvatarPath);
        }

        return destinationPath;
    }

    public void DeleteManagedAvatar(string avatarPath)
    {
        if (string.IsNullOrWhiteSpace(avatarPath) || !File.Exists(avatarPath))
        {
            return;
        }

        string fullPath = Path.GetFullPath(avatarPath);
        string managedRoot = Path.GetFullPath(_avatarFolder) + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(managedRoot, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        File.Delete(fullPath);
    }
}
