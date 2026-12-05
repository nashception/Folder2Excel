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
    public bool Selected { get; set; }
    
    public double UsedPercentage =>
        TotalSize > 0
            ? (double)(TotalSize - AvailableFreeSpace) / TotalSize * 100
            : 0;

    public string StorageDescription =>
        $"{AvailableFreeSpace / 1024d / 1024 / 1024:N1} GB free of " +
        $"{TotalSize / 1024d / 1024 / 1024:N1} GB";
}