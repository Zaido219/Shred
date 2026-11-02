using Shred.Core.Models;
using Shred.Core.Scanner;

namespace Shred.Core.FileHandler;

public class FileHandler(IFileScanner scanner) : IFileHandler
{
    public IEnumerable<IGrouping<string, FileEntry>> GroupByFolder(string directoryPath, ScanOptions scanOptions)
    {
        var scanResult = scanner.Scan(directoryPath, scanOptions);
        return scanResult.Entries
            .GroupBy(entry => entry.ParentFolder);
    }
}