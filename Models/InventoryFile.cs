namespace Folder2Excel.Models;

public sealed record InventoryFile(
    string Category,
    string DriveName,
    string Directory,
    string FileName,
    long SizeBytes
)
{
    public string FormattedSize => FormatFileSize(SizeBytes);

    private static string FormatFileSize(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];

        double size = bytes;
        var unit = 0;

        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        return $"{size:0.##} {units[unit]}";
    }
}