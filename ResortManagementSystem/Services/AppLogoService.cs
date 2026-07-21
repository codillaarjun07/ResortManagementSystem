using System.IO;

namespace ResortManagementSystem.Services;

public class AppLogoService
{
    public string SaveLogo(string sourcePath)
    {
        string appFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ResortManagementSystem",
            "AppAssets");

        Directory.CreateDirectory(appFolder);

        string extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        string fileName = $"logo-{Guid.NewGuid():N}{extension}";
        string destinationPath = Path.Combine(appFolder, fileName);

        File.Copy(sourcePath, destinationPath, true);
        return destinationPath;
    }
}
