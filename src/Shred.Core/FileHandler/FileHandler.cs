using Shred.Core.Models;
using Shred.Core.Scanner;

namespace Shred.Core.FileHandler;

public class FileHandler() : IFileHandler
{
    public IEnumerable<IGrouping<string, FileEntry>> GroupByFolder(IEnumerable<FileEntry> fileEntries)
    {
        return fileEntries.GroupBy(entry => entry.ParentFolder);
    }
}