using Shred.Core.Models;
using Shred.Core.Scanner;

namespace Shred.Core.FileHandler;

public class FileHandler(IFileScanner scanner) : IFileHandler
{
    public IEnumerable<IGrouping<string, FileEntry>> GroupByFolder(IEnumerable<FileEntry> fileEntries)
    {
        var scanResult = scanner.Scan(directoryPath, scanOptions);
        return scanResult.Entries
            .GroupBy(entry => entry.ParentFolder);
    }
}