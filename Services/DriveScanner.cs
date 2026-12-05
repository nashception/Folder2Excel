using Folder2Excel.Models;

namespace Folder2Excel.Services;

public sealed class DriveScanner
{
    public IEnumerable<FileRecord> Scan(string rootPath)
    {
        var pendingDirectories = new Stack<string>();
        pendingDirectories.Push(rootPath);

        while (pendingDirectories.Count > 0)
        {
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
                FileRecord? record = null;

                try
                {
                    var info = new FileInfo(file);

                    record = new FileRecord(
                        info.Name,
                        Path.GetRelativePath(rootPath, file),
                        info.Extension,
                        info.Length,
                        info.LastWriteTime,
                        info.FullName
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
                    yield return record;
                }
            }
        }
    }
}