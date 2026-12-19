namespace Shred.Core.Models;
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