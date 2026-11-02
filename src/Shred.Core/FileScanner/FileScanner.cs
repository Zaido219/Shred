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
    public IEnumerable<FileEntry> Scan(string directoryPath, ScanOptions? scanOptions = null)
    {
        ArgumentNullException.ThrowIfNull(directoryPath);
        scanOptions ??= new ScanOptions();

        if ((File.GetAttributes(directoryPath) & FileAttributes.ReparsePoint) != 0)
        {
            yield break;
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


        while (directoriesToScan.Count > 0)
        {
            var currentDirectory = directoriesToScan.Pop();
            foreach (var filePath in Directory.EnumerateFiles(currentDirectory, "*", enumerateOptions))
            {

                FileEntry fileEntry;
                try
                {
                    fileEntry = FileEntry.FromFileInfo(new FileInfo(filePath));
                }
                catch (UnauthorizedAccessException)
                {
                    // we are meant to skip here so i guess continue will suffice
                    continue;
                }
                catch (PathTooLongException)
                {
                    continue;
                }
                catch (FileNotFoundException)
                {
                    continue;
                }
                catch (IOException)
                {
                    continue;
                }
                yield return fileEntry;
            }
            foreach (var childDirectory in Directory.EnumerateDirectories(currentDirectory, "*", enumerateOptions))
            {
                var directoryName = Path.GetFileName(childDirectory);

                if (!IgnoreList.Contains(directoryName))
                {
                    directoriesToScan.Push(childDirectory);
                }
            }
        }

    }
}