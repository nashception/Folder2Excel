using System.Collections.Concurrent;
using System.IO.Enumeration;
using System.Threading.Channels;
using Folder2Excel.Models;

namespace Folder2Excel.Services;

public sealed class DriveScanner
{
    private static readonly int WorkerCount =
        Environment.ProcessorCount;

    private readonly record struct EntryInfo(
        string FullPath,
        string Name,
        bool IsDirectory,
        bool IsReparsePoint,
        long Length,
        DateTime LastModified);

    public IEnumerable<FileRecord> Scan(
        string rootPath,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default,
        string? relativePathRoot = null,
        int initialFileCount = 0)
    {
        relativePathRoot ??= rootPath;
        var directories = Channel.CreateUnbounded<string>(
            new UnboundedChannelOptions
            {
                SingleReader = false,
                SingleWriter = false
            });

        var files = new ConcurrentBag<FileRecord>();

        var pendingDirectories = 1;
        var fileCount = initialFileCount;
        long lastProgressReport = Environment.TickCount64;

        directories.Writer.TryWrite(rootPath);

        var workers = Enumerable.Range(0, WorkerCount)
            .Select(_ => Task.Run(async () =>
            {
                await foreach (var directory in directories.Reader.ReadAllAsync(
                                   cancellationToken))
                {
                    try
                    {
                        var options = new EnumerationOptions
                        {
                            RecurseSubdirectories = false,
                            IgnoreInaccessible = true,
                            ReturnSpecialDirectories = false
                        };

                        var entries = new FileSystemEnumerable<EntryInfo>(
                            directory,
                            (ref FileSystemEntry entry) => new EntryInfo(
                                entry.ToFullPath(),
                                entry.FileName.ToString(),
                                entry.IsDirectory,
                                (entry.Attributes & FileAttributes.ReparsePoint) != 0,
                                entry.Length,
                                entry.LastWriteTimeUtc.LocalDateTime),
                            options);

                        foreach (var entry in entries)
                        {
                            cancellationToken.ThrowIfCancellationRequested();

                            if (entry.IsDirectory)
                            {
                                if (!entry.IsReparsePoint)
                                {
                                    Interlocked.Increment(ref pendingDirectories);

                                    await directories.Writer.WriteAsync(
                                        entry.FullPath,
                                        cancellationToken);
                                }

                                continue;
                            }

                            files.Add(new FileRecord(
                                entry.Name,
                                Path.GetRelativePath(
                                    relativePathRoot,
                                    Path.GetDirectoryName(entry.FullPath)!),
                                Path.GetExtension(entry.Name),
                                entry.Length,
                                entry.LastModified));

                            Interlocked.Increment(ref fileCount);

                            var now = Environment.TickCount64;
                            var last = Interlocked.Read(ref lastProgressReport);

                            if (now - last >= 100 &&
                                Interlocked.CompareExchange(
                                    ref lastProgressReport, now, last) == last)
                            {
                                progress?.Report(Volatile.Read(ref fileCount));
                            }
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
                    finally
                    {
                        if (Interlocked.Decrement(ref pendingDirectories) == 0)
                        {
                            directories.Writer.TryComplete();
                        }
                    }
                }
            }, cancellationToken))
            .ToArray();

        try
        {
            Task.WhenAll(workers).GetAwaiter().GetResult();
        }
        catch
        {
            directories.Writer.TryComplete();
            cancellationToken.ThrowIfCancellationRequested();
            throw;
        }

        return files;
    }
}