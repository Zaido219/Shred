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
    public string ParentFolder => System.IO.Path.GetDirectoryName(Path) ?? string.Empty;
    public DateTime LastTouchedUtc =>
        new[] { CreatedUtc, ModifiedUtc, AccessedUtc }.Max();
    public static FileEntry FromFileInfo(FileInfo f) => new(
        f.FullName,
        f.Name,
        f.Extension,
        f.Length,
        f.CreationTimeUtc,
        f.LastWriteTimeUtc,
        f.LastAccessTimeUtc);
}