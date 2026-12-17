using Shred.Core.Models;

namespace Shred.Core.Scanner;

public class FileScanner : IFileScanner
{
    private static readonly HashSet<string> IgnoreList =
        new(StringComparer.OrdinalIgnoreCase)
        {
        ".git",
        "node_modules",
        "bin",
        "obj",
        "AppData",
        "$RECYCLE.BIN",
        "System Volume Information"
        };
    public ScanResult Scan(string directoryPath, ScanOptions? scanOptions = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(directoryPath);
        scanOptions ??= new ScanOptions();
        cancellationToken.ThrowIfCancellationRequested();

        FileAttributes rootAttributes;
        try
        {
            rootAttributes = File.GetAttributes(directoryPath);
        }
        catch (FileNotFoundException)
        {
            return new ScanResult();
        }
        catch (DirectoryNotFoundException)
        {
            return new ScanResult();
        }

        if ((rootAttributes & FileAttributes.ReparsePoint) != 0)
        {
            return new ScanResult();
        }

        var attributesToSkip = FileAttributes.Hidden
            | FileAttributes.System
            | FileAttributes.ReparsePoint;

        if (scanOptions.IncludeHidden)
            attributesToSkip &= ~FileAttributes.Hidden;

        if (scanOptions.IncludeSystem)
            attributesToSkip &= ~FileAttributes.System;

        var enumerateOptions = new EnumerationOptions
        {
            AttributesToSkip = attributesToSkip,
            RecurseSubdirectories = false,
            IgnoreInaccessible = true
        };

        var directoriesToScan = new Stack<string>();
        directoriesToScan.Push(directoryPath);

        List<FileEntry> fileEntries = new();
        List<SkippedFile> skippedFiles = new();

        while (directoriesToScan.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var currentDirectory = directoriesToScan.Pop();
            foreach (var filePath in Directory.EnumerateFiles(currentDirectory, "*", enumerateOptions))
            {
                cancellationToken.ThrowIfCancellationRequested();

                FileEntry fileEntry;
                try
                {
                    fileEntry = FileEntry.FromFileInfo(new FileInfo(filePath));
                    fileEntries.Add(fileEntry);
                }
                catch (UnauthorizedAccessException)
                {
                    SkippedFile skippedFile = new SkippedFile();
                    skippedFile.FilePath = filePath;
                    skippedFile.SkippedReason = "UnauthorizedAccessException";

                    skippedFiles.Add(skippedFile);

                    continue;
                }
                catch (PathTooLongException)
                {
                    SkippedFile skippedFile = new SkippedFile();
                    skippedFile.FilePath = filePath;
                    skippedFile.SkippedReason = "PathTooLongException";

                    skippedFiles.Add(skippedFile);

                    continue;
                }
                catch (FileNotFoundException)
                {
                    SkippedFile skippedFile = new SkippedFile();
                    skippedFile.FilePath = filePath;
                    skippedFile.SkippedReason = "FileNotFoundException";

                    skippedFiles.Add(skippedFile);

                    continue;
                }
                catch (IOException)
                {
                    SkippedFile skippedFile = new SkippedFile();
                    skippedFile.FilePath = filePath;
                    skippedFile.SkippedReason = "IOException";

                    skippedFiles.Add(skippedFile);

                    continue;
                }
            }
            foreach (var childDirectory in Directory.EnumerateDirectories(currentDirectory, "*", enumerateOptions))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var directoryName = Path.GetFileName(childDirectory);

                if (!IgnoreList.Contains(directoryName))
                {
                    directoriesToScan.Push(childDirectory);
                }
            }
        }
        // return one ScanResult from those 2 collections
                ScanResult scanResult = new ScanResult();
                scanResult.Entries = fileEntries;
                scanResult.SkippedFiles = skippedFiles;


                return scanResult;

    }
}