using Folder2Excel.Models;

namespace Folder2Excel.Services;

public sealed class DriveScanner
{
    public IEnumerable<FileRecord> Scan(
        string rootPath,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var pendingDirectories = new Stack<string>();
        pendingDirectories.Push(rootPath);

        var fileCount = 0;
        while (pendingDirectories.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var currentDirectory = pendingDirectories.Pop();

            string[] subdirectories;

            try
            {
                subdirectories = Directory.GetDirectories(currentDirectory);
            }
            catch (UnauthorizedAccessException)
            {
                continue;
            }
            catch (IOException)
            {
                continue;
            }

            foreach (var directory in subdirectories)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var attributes = File.GetAttributes(directory);

                    // Avoid junctions and symbolic links to prevent loops.
                    if ((attributes & FileAttributes.ReparsePoint) == 0)
                    {
                        pendingDirectories.Push(directory);
                    }
                }
                catch (UnauthorizedAccessException)
                {
                    // Skip inaccessible directories.
                }
                catch (IOException)
                {
                    // Skip directories that are no longer accessible.
                }
            }

            string[] files;

            try
            {
                files = Directory.GetFiles(currentDirectory);
            }
            catch (UnauthorizedAccessException)
            {
                continue;
            }
            catch (IOException)
            {
                continue;
            }

            foreach (var file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                FileRecord? record = null;

                try
                {
                    var info = new FileInfo(file);

                    record = new FileRecord(
                        info.Name,
                        Path.GetRelativePath(rootPath, Path.GetDirectoryName(file)!),
                        info.Extension,
                        info.Length,
                        info.LastWriteTime
                    );
                }
                catch (UnauthorizedAccessException)
                {
                    // Skip inaccessible files.
                }
                catch (IOException)
                {
                    // Skip files that are no longer accessible.
                }

                if (record is not null)
                {
                    fileCount++;

                    if (fileCount % 100 == 0)
                        progress?.Report(fileCount);

                    yield return record;
                }
            }
        }
    }
}