namespace Folder2Excel.Models;

public sealed class DriveEntry
{
    public string Name { get; init; } = string.Empty;
    public string RootPath { get; init; } = string.Empty;
    public string VolumeLabel { get; init; } = string.Empty;
    public string DriveFormat { get; init; } = string.Empty;
    public long TotalSize { get; init; }
    public long AvailableFreeSpace { get; init; }
    public DriveType DriveType { get; init; }
}