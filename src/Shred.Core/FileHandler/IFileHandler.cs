namespace Shred.Core.FileHandler;

using Core.Models;
public interface IFileHandler
{
    IEnumerable<IGrouping<string, FileEntry>> GroupByFolder(
        IEnumerable<FileEntry> entries);
}