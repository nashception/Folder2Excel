namespace Folder2Excel.Models;

public sealed record CategoryDrive(
    Guid Id,
    string Name,
    long AvailableSpace,
    DateTime InsertionTime
);