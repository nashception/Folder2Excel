using Folder2Excel.Models;

namespace Folder2Excel.Services;

public sealed class FolderDiscovery
{
    public IReadOnlyList<FolderEntry> GetFolders(DriveEntry drive)
    {
        var folders = new List<FolderEntry>();

        try
        {
            foreach (var path in Directory.EnumerateDirectories(drive.RootPath))
            {
                try
                {
                    var attributes = File.GetAttributes(path);

                    if ((attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0)
                        continue;

                    folders.Add(new FolderEntry(
                        drive,
                        Path.GetFileName(path),
                        path));
                }
                catch (UnauthorizedAccessException)
                {
                    // Skip inaccessible folders
                }
                catch (IOException)
                {
                    // Skip unavailable folders
                }
            }
        }
        catch (UnauthorizedAccessException)
        {
            // Root is inaccessible
        }
        catch (IOException)
        {
            // Drive is unavailable
        }

        return folders.OrderBy(folder => folder.Name).ToList();
    }
}