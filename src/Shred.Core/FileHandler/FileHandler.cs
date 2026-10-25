using Shred.Core.Models;
using Shred.Core.Scanner;

namespace Shred.Core.FileHandler;

public class FileHandler(IFileScanner scanner) : IFileHandler
{
    public IEnumerable<IGrouping<string, FileEntry>> GroupByFolder(string directoryPath)
    {
        return scanner.Scan(directoryPath)
            .GroupBy(entry => entry.ParentFolder);
    }
}