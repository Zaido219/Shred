using Shred.Core.Models;

namespace Shred.Core.Scanner;
public class FileScanner : IFileScanner
{
    private static HashSet<string> IgnoreList =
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

        if(scanOptions.IncludeHidden)
            attributesToSkip &= ~FileAttributes.Hidden;

        if(scanOptions.IncludeSystem)
            attributesToSkip &= ~FileAttributes.System;

        var enumerateOptions = new EnumerationOptions
        {
            AttributesToSkip = attributesToSkip,
            RecurseSubdirectories = true,
            IgnoreInaccessible = true
        };

        foreach (var filePath in Directory.EnumerateFiles(
                directoryPath, "*", enumerateOptions))
        {
            yield return FileEntry.FromFileInfo(new FileInfo(filePath));
        }

    }
}