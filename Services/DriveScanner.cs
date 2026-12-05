using System.Collections.Concurrent;
using System.Threading.Channels;
using Folder2Excel.Models;

namespace Folder2Excel.Services;

public sealed class DriveScanner
{
    private static readonly int WorkerCount =
        Environment.ProcessorCount;

    public IEnumerable<FileRecord> Scan(
        string rootPath,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var directories = Channel.CreateUnbounded<string>(
            new UnboundedChannelOptions
            {
                SingleReader = false,
                SingleWriter = false
            });

        var files = new ConcurrentBag<FileRecord>();

        var pendingDirectories = 1;
        var fileCount = 0;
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
                        foreach (var subdirectory in
                                 Directory.EnumerateDirectories(directory))
                        {
                            cancellationToken.ThrowIfCancellationRequested();

                            try
                            {
                                var attributes = File.GetAttributes(subdirectory);

                                if ((attributes & FileAttributes.ReparsePoint) != 0)
                                    continue;

                                Interlocked.Increment(ref pendingDirectories);
                                await directories.Writer.WriteAsync(
                                    subdirectory,
                                    cancellationToken);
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

                        foreach (var file in Directory.EnumerateFiles(directory))
                        {
                            cancellationToken.ThrowIfCancellationRequested();

                            try
                            {
                                var info = new FileInfo(file);

                                files.Add(new FileRecord(
                                    info.Name,
                                    Path.GetRelativePath(
                                        rootPath,
                                        Path.GetDirectoryName(file)!),
                                    info.Extension,
                                    info.Length,
                                    info.LastWriteTime));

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
                            catch (UnauthorizedAccessException)
                            {
                                // Skip inaccessible files.
                            }
                            catch (IOException)
                            {
                                // Skip files that are no longer accessible.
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