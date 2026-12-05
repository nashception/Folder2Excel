using Folder2Excel.Models;

namespace Folder2Excel.Services;

public sealed class DriveDiscovery
{
    public IReadOnlyList<DriveEntry> GetDrives()
    {
        return DriveInfo.GetDrives()
            .Where(drive =>
                drive.IsReady &&
                drive.DriveType is DriveType.Fixed or DriveType.Removable)
            .Select(drive => new DriveEntry
            {
                Name = string.IsNullOrWhiteSpace(drive.VolumeLabel)
                    ? $"Local Disk ({drive.Name.TrimEnd('\\')})"
                    : $"{drive.VolumeLabel} ({drive.Name.TrimEnd('\\')})",

                RootPath = drive.RootDirectory.FullName,
                VolumeLabel = drive.VolumeLabel,
                DriveFormat = drive.DriveFormat,
                TotalSize = drive.TotalSize,
                AvailableFreeSpace = drive.AvailableFreeSpace,
                DriveType = drive.DriveType
            })
            .ToList();
    }
}