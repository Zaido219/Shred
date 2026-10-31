using Shred.Core.Models;

namespace Shred.Core.Scanner;
public class FileScanner : IFileScanner
{
    public IEnumerable<FileEntry> Scan(string directoryPath, ScanOptions scanOptions)
    {
        ArgumentNullException.ThrowIfNull(directoryPath);
        foreach (var filePath in Directory.EnumerateFiles(directoryPath))
        {
            yield return FileEntry.FromFileInfo(new FileInfo(filePath));
        }

    }
}