using System.IO;

namespace ResortManagementSystem.Services;

public class ProfileImageService
{
    public string SaveProfileImage(string sourcePath)
    {
        string appFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ResortManagementSystem",
            "ProfileImages");

        Directory.CreateDirectory(appFolder);

        string extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        string fileName = $"{Guid.NewGuid():N}{extension}";
        string destinationPath = Path.Combine(appFolder, fileName);

        File.Copy(sourcePath, destinationPath, true);
        return destinationPath;
    }
}
