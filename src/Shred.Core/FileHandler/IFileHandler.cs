using Shred.Core.Models;

namespace Shred.Core.FileHandler;

public interface IFileHandler
{
    IEnumerable<IGrouping<string, FileEntry>> GroupByFolder(string directoryPath, ScanOptions scanOptions);
}