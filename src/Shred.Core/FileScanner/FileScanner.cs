using Shred.Core.Models;

namespace Shred.Core.Scanner;

public class FileScanner : IFileScanner
{
    public const int ProgressBatchSize = 100;

    private static readonly HashSet<string> IgnoreList = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git",
        "node_modules",
        "bin",
        "obj",
        "AppData",
        "$RECYCLE.BIN",
        "System Volume Information"
    };

    public ScanResult Scan(
        string directoryPath,
        ScanOptions? scanOptions = null,
        CancellationToken cancellationToken = default,
        IProgress<ScanProgress>? progress = null)
    {
        ArgumentNullException.ThrowIfNull(directoryPath);
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsScannableDirectory(directoryPath))
            return new ScanResult();

        var enumerationOptions = CreateEnumerationOptions(scanOptions ?? new ScanOptions());
        var entries = new List<FileEntry>();
        var skipped = new List<SkippedFile>();
        var processedCount = 0;

        var pending = new Stack<DirectoryInfo>();
        pending.Push(new DirectoryInfo(directoryPath));

        while (pending.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var directory = pending.Pop();

            try
            {
                foreach (var file in directory.GetFiles("*", enumerationOptions))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    AddFile(file, entries, skipped);

                    if (++processedCount % ProgressBatchSize == 0)
                        ReportProgress(progress, entries, skipped);
                }

                PushChildDirectories(directory, enumerationOptions, pending, cancellationToken);
            }
            catch (Exception ex) when (IsFileSystemError(ex))
            {
                skipped.Add(CreateSkipped(directory.FullName, ex));
            }
        }

        ReportProgress(progress, entries, skipped);

        return new ScanResult
        {
            Entries = entries,
            SkippedFiles = skipped
        };
    }

    private static bool IsScannableDirectory(string path)
    {
        try
        {
            var attributes = File.GetAttributes(path);

            return attributes.HasFlag(FileAttributes.Directory)
                && !attributes.HasFlag(FileAttributes.ReparsePoint);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return false;
        }
    }

    private static EnumerationOptions CreateEnumerationOptions(ScanOptions options)
    {
        var attributesToSkip = FileAttributes.ReparsePoint;

        if (!options.IncludeHidden)
            attributesToSkip |= FileAttributes.Hidden;

        if (!options.IncludeSystem)
            attributesToSkip |= FileAttributes.System;

        return new EnumerationOptions
        {
            AttributesToSkip = attributesToSkip,
            RecurseSubdirectories = false,
            IgnoreInaccessible = true
        };
    }

    private static void AddFile(FileInfo file, List<FileEntry> entries, List<SkippedFile> skipped)
    {
        try
        {
            entries.Add(FileEntry.FromFileInfo(file));
        }
        catch (Exception ex) when (IsFileSystemError(ex))
        {
            skipped.Add(CreateSkipped(file.FullName, ex));
        }
    }

    private static void PushChildDirectories(
        DirectoryInfo directory,
        EnumerationOptions options,
        Stack<DirectoryInfo> pending,
        CancellationToken cancellationToken)
    {
        foreach (var child in directory.GetDirectories("*", options))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!IgnoreList.Contains(child.Name))
                pending.Push(child);
        }
    }

    // PathTooLongException, FileNotFoundException and DirectoryNotFoundException derive from IOException.
    private static bool IsFileSystemError(Exception ex) =>
        ex is IOException or UnauthorizedAccessException;

    private static SkippedFile CreateSkipped(string path, Exception ex) => new()
    {
        FilePath = path,
        SkippedReason = ex.GetType().Name
    };

    private static void ReportProgress(
        IProgress<ScanProgress>? progress,
        List<FileEntry> entries,
        List<SkippedFile> skipped) =>
        progress?.Report(new ScanProgress(entries.Count, skipped.Count));
}