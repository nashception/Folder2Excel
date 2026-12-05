namespace Folder2Excel.Models;

public sealed record FileRecord(
    string Name,
    string RelativePath,
    string Extension,
    long SizeBytes,
    DateTime LastModified,
    string FullPath
);