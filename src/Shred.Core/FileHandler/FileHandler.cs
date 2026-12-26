using Shred.Core.Models;
using Shred.Core.Scanner;

namespace Shred.Core.FileHandler;

public class FileHandler : IFileHandler
{
    public IEnumerable<IGrouping<string, FileEntry>> GroupByFolder(
        IEnumerable<FileEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        return entries
            .GroupBy(entry => entry.ParentFolder, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
