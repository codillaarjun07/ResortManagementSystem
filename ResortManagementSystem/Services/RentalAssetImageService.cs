using System.IO;

namespace ResortManagementSystem.Services;

public sealed class RentalAssetImageService
{
    private readonly string _imageFolder;

    public RentalAssetImageService()
    {
        _imageFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ResortManagementSystem",
            "RentalAssets");
        Directory.CreateDirectory(_imageFolder);
    }

    public string SaveImage(string sourcePath)
    {
        if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
        {
            throw new FileNotFoundException("The selected rental asset image was not found.", sourcePath);
        }

        string extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png"))
        {
            throw new InvalidOperationException("Only JPG, JPEG, and PNG images are supported.");
        }

        string destination = Path.Combine(
            _imageFolder,
            $"rental_{DateTime.Now:yyyyMMddHHmmssfff}_{Guid.NewGuid():N}{extension}");
        File.Copy(sourcePath, destination, overwrite: false);
        return destination;
    }
}
