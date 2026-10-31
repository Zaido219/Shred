using System.Reflection;
using Shred.Core.Models;

namespace Shred.Core.Scanner;
public class FileScanner : IFileScanner
{
    public IEnumerable<FileEntry> Scan(string directoryPath, ScanOptions? scanOptions = null)
    {
        ArgumentNullException.ThrowIfNull(directoryPath);
        scanOptions ??= new ScanOptions();

        var attributesToSkip = FileAttributes.Hidden | FileAttributes.System;

        if(scanOptions.IncludeHidden)
            attributesToSkip &= ~FileAttributes.Hidden;

        if(scanOptions.IncludeSystem)
            attributesToSkip &= ~FileAttributes.System;

        var enumerateOptions = new EnumerationOptions
        {
            AttributesToSkip = attributesToSkip
        };

        foreach (var filePath in Directory.EnumerateFiles(
                directoryPath, "*", enumerateOptions))
        {
            yield return FileEntry.FromFileInfo(new FileInfo(filePath));
        }

    }
}