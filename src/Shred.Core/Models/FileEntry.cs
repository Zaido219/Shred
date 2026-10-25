namespace Shred.Core.Models;
// A record is a C# type for plain data. You declare the fields once, 
// and the compiler generates the constructor, read-only properties,
//  and value-based equality (two entries with the same values count as equal). 
// FileEntry is only a description of one file (path, size, dates), so it holds data and has no 
// behavior beyond a few computed values.
public sealed record FileEntry(
    string Path,
    string Name,
    string Extension,
    long SizeBytes,
    DateTime CreatedUtc,
    DateTime ModifiedUtc,
    DateTime AccessedUtc)
{
    // computed from other fields not stored
    public string ParentFolder => System.IO.Path.GetDirectoryName(Path) ?? string.Empty;
    // 'Last touch' the most recent of the three timestamp
    public DateTime LastTouchedUtc =>
        new[] { CreatedUtc, ModifiedUtc, AccessedUtc }.Max();
    // Builds an entry from a FileInfo, which is what the scanner (T1.2) will have
    public static FileEntry FromFileInfo(FileInfo f) => new(
        f.FullName,
        f.Name,
        f.Extension,
        f.Length,
        f.CreationTimeUtc,
        f.LastWriteTimeUtc,
        f.LastAccessTimeUtc);
}