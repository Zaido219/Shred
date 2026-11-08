public sealed class FolderGroup : IGrouping<string, FileEntry>
{
    public string Key { get; }
    private readonly IReadOnlyList<FileEntry> _entries;

    public FolderGroup(string key, IEnumerable<FileEntry> entries)
    {
        Key = key;
        _entries = entries.ToList();
    }

    public IEnumerator<FileEntry> GetEnumerator() => _entries.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}