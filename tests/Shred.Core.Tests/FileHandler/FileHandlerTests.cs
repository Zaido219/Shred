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

    [Fact]
    public void GroupByFolder_OrdersFoldersByFirstAppearance()
    {
        var firstFolder = Path.Combine("root", "first");
        var secondFolder = Path.Combine("root", "second");
        var thirdFolder = Path.Combine("root", "third");
        var entries = new[]
        {
            CreateEntry(Path.Combine(secondFolder, "b1.txt")),
            CreateEntry(Path.Combine(firstFolder, "a1.txt")),
            CreateEntry(Path.Combine(thirdFolder, "c1.txt")),
            CreateEntry(Path.Combine(secondFolder, "b2.txt")),
            CreateEntry(Path.Combine(firstFolder, "a2.txt"))
        };
        var handler = new global::Shred.Core.FileHandler.FileHandler();

        var groups = handler.GroupByFolder(entries).ToList();

        Assert.Equal(
            new[] { secondFolder, firstFolder, thirdFolder },
            groups.Select(group => group.Key));
    }

    [Fact]
    public void GroupByFolder_KeepsFileOrderWithinFolder()
    {
        var folder = Path.Combine("root", "folder");
        var entries = new[]
        {
            CreateEntry(Path.Combine(folder, "c.txt")),
            CreateEntry(Path.Combine(folder, "a.txt")),
            CreateEntry(Path.Combine(folder, "b.txt"))
        };
        var handler = new global::Shred.Core.FileHandler.FileHandler();

        var group = Assert.Single(handler.GroupByFolder(entries));

        Assert.Equal(
            new[] { "c.txt", "a.txt", "b.txt" },
            group.Select(entry => entry.Name));
    }

    [Fact]
    public void GroupByFolder_EmptyInput_ReturnsEmptySequence()
    {
        var handler = new global::Shred.Core.FileHandler.FileHandler();

        var groups = handler.GroupByFolder(Array.Empty<FileEntry>());

        Assert.Empty(groups);
    }

    [Fact]
    public void GroupByFolder_NullInput_ThrowsArgumentNullException()
    {
        var handler = new global::Shred.Core.FileHandler.FileHandler();

        Assert.Throws<ArgumentNullException>(() => handler.GroupByFolder(null!));
    }

    [Fact]
    public void GroupByFolder_ReadsInputImmediately()
    {
        var folder = Path.Combine("root", "folder");
        var entries = new List<FileEntry>
        {
            CreateEntry(Path.Combine(folder, "one.txt"))
        };
        var handler = new global::Shred.Core.FileHandler.FileHandler();

        var groups = handler.GroupByFolder(entries);
        entries.Add(CreateEntry(Path.Combine(folder, "two.txt")));

        var group = Assert.Single(groups);
        Assert.Equal(new[] { "one.txt" }, group.Select(entry => entry.Name));
    }

    [Fact]
    public void GroupByFolder_MergesFoldersThatDifferOnlyByCase()
    {
        var upperFolder = Path.Combine("Root", "Folder");
        var lowerFolder = Path.Combine("root", "folder");
        var entries = new[]
        {
            CreateEntry(Path.Combine(upperFolder, "one.txt")),
            CreateEntry(Path.Combine(lowerFolder, "two.txt")),
            CreateEntry(Path.Combine(upperFolder, "three.txt"))
        };
        var handler = new global::Shred.Core.FileHandler.FileHandler();

        var group = Assert.Single(handler.GroupByFolder(entries));

        Assert.Equal(upperFolder, group.Key);
        Assert.Equal(
            new[] { "one.txt", "two.txt", "three.txt" },
            group.Select(entry => entry.Name));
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
