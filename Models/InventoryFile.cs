namespace Folder2Excel.Models;

public sealed record InventoryFile(
    string Path,
    long SizeBytes,
    string DriveName
);