using System.IO;

namespace ResortManagementSystem.Services;

public class RoomImageService
{
    public string SaveRoomImage(string sourcePath)
    {
        string appFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ResortManagementSystem",
            "RoomImages");

        Directory.CreateDirectory(appFolder);

        string extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        string fileName = $"{Guid.NewGuid():N}{extension}";
        string destinationPath = Path.Combine(appFolder, fileName);

        File.Copy(sourcePath, destinationPath, true);
        return destinationPath;
    }
}
