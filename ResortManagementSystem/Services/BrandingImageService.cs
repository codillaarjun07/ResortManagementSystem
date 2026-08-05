using System.IO;

namespace ResortManagementSystem.Services;

public class BrandingImageService
{
    // LANDING_LOGIN_PATCH_V1
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".bmp"];

    public string SaveLoginBackground(string sourcePath)
    {
        string extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Select a JPG, JPEG, PNG, or BMP image.");
        }

        string appFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ResortManagementSystem",
            "Branding");

        Directory.CreateDirectory(appFolder);

        string fileName = $"login-background-{Guid.NewGuid():N}{extension}";
        string destinationPath = Path.Combine(appFolder, fileName);
        File.Copy(sourcePath, destinationPath, true);
        return destinationPath;
    }
}
