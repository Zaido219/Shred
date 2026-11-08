using Shred.Core.Models;
using Shred.Core.Scanner;

namespace Shred.Core.FileHandler;

public class FileHandler() : IFileHandler
{
    public static IEnumerable<IGrouping<string, FileEntry>> GroupByFolder(
    IEnumerable<FileEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var folderBuckets = new Dictionary<string, List<FileEntry>>();
        var firstIndexByFolder = new Dictionary<string, int>();

        var indexedEntries = entries.Select((entry, index) => new { entry, index });

        foreach (var item in indexedEntries)
        {
            var folder = item.entry.ParentFolder;

            if (!folderBuckets.TryGetValue(folder, out var bucket))
            {
                bucket = new List<FileEntry>();
                folderBuckets[folder] = bucket;
                firstIndexByFolder[folder] = item.index;
            }

            bucket.Add(item.entry);
        }

        return folderBuckets
            .OrderBy(pair => firstIndexByFolder[pair.Key])
            .Select(pair => new FolderGroup(pair.Key, pair.Value));
    }
}