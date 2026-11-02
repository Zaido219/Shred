using Shred.Core.FileHandler;
using Shred.Core.Models;

namespace Shred.Core.Tests;

public class FileHandlerTests
{
    [Fact]
    public void GroupByFolder_GroupsScannedEntriesByParentFolder()
    {
        var firstFolder = Path.Combine("root", "first");
        var secondFolder = Path.Combine("root", "second");
        var entries = new[]
        {
            CreateEntry(Path.Combine(firstFolder, "one.txt")),
            CreateEntry(Path.Combine(firstFolder, "two.txt")),
            CreateEntry(Path.Combine(secondFolder, "three.txt"))
        };
        var handler = new global::Shred.Core.FileHandler.FileHandler();

        var groups = handler.GroupByFolder(entries).ToDictionary(group => group.Key);

        Assert.Equal(2, groups.Count);
        Assert.Equal(
            new[] { "one.txt", "two.txt" },
            groups[firstFolder].Select(entry => entry.Name).OrderBy(name => name));
        Assert.Equal(
            new[] { "three.txt" },
            groups[secondFolder].Select(entry => entry.Name));
    }

    private static FileEntry CreateEntry(string path) => new(
        path,
        Path.GetFileName(path),
        Path.GetExtension(path),
        0,
        DateTime.UnixEpoch,
        DateTime.UnixEpoch,
        DateTime.UnixEpoch);
}
