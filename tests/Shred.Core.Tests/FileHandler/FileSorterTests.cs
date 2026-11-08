using Shred.Core.FileHandler;
using Shred.Core.Models;

namespace Shred.Core.Tests;

public class FileSorterTests
{
    [Fact]
    public void Sort_ByTouch_Descending_OrdersNewestFirst()
    {
        var older = CreateEntry("b.txt", touched: new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var newer = CreateEntry("a.txt", touched: new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        var result = FileSorter.Sort(
            [older, newer],
            new SortOptions(SortKey.Touch, Descending: true, Top: null));

        Assert.Equal(["a.txt", "b.txt"], result.Select(entry => entry.Name));
    }

    [Fact]
    public void Sort_ByTouch_Ascending_OrdersOldestFirst()
    {
        var older = CreateEntry("b.txt", touched: new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var newer = CreateEntry("a.txt", touched: new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        var result = FileSorter.Sort(
            [older, newer],
            new SortOptions(SortKey.Touch, Descending: false, Top: null));

        Assert.Equal(["b.txt", "a.txt"], result.Select(entry => entry.Name));
    }

    [Fact]
    public void Sort_BySize_Descending_OrdersLargestFirst()
    {
        var small = CreateEntry("small.txt", size: 10);
        var large = CreateEntry("large.txt", size: 30);
        var medium = CreateEntry("medium.txt", size: 20);

        var result = FileSorter.Sort(
            [small, large, medium],
            new SortOptions(SortKey.Size, Descending: true, Top: null));

        Assert.Equal(["large.txt", "medium.txt", "small.txt"], result.Select(entry => entry.Name));
    }

    [Fact]
    public void Sort_BySize_Ascending_OrdersSmallestFirst()
    {
        var small = CreateEntry("small.txt", size: 10);
        var large = CreateEntry("large.txt", size: 30);
        var medium = CreateEntry("medium.txt", size: 20);

        var result = FileSorter.Sort(
            [large, small, medium],
            new SortOptions(SortKey.Size, Descending: false, Top: null));

        Assert.Equal(["small.txt", "medium.txt", "large.txt"], result.Select(entry => entry.Name));
    }

    [Fact]
    public void Sort_ByCreated_Descending_OrdersNewestFirst()
    {
        var older = CreateEntry("older.txt", created: new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var newer = CreateEntry("newer.txt", created: new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        var result = FileSorter.Sort(
            [older, newer],
            new SortOptions(SortKey.Created, Descending: true, Top: null));

        Assert.Equal(["newer.txt", "older.txt"], result.Select(entry => entry.Name));
    }

    [Fact]
    public void Sort_ByCreated_Ascending_OrdersOldestFirst()
    {
        var older = CreateEntry("older.txt", created: new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var newer = CreateEntry("newer.txt", created: new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        var result = FileSorter.Sort(
            [newer, older],
            new SortOptions(SortKey.Created, Descending: false, Top: null));

        Assert.Equal(["older.txt", "newer.txt"], result.Select(entry => entry.Name));
    }

    [Fact]
    public void Sort_ByType_OrdersByExtensionThenName_CaseInsensitive()
    {
        FileEntry[] entries =
        [
            CreateEntry("z.txt"),
            CreateEntry("a.TXT"),
            CreateEntry("b.md"),
            CreateEntry("c.txt")
        ];

        var result = FileSorter.Sort(
            entries,
            new SortOptions(SortKey.Type, Descending: false, Top: null));

        Assert.Equal(["b.md", "a.TXT", "c.txt", "z.txt"], result.Select(entry => entry.Name));
    }

    [Fact]
    public void Sort_ByType_Descending_FlipsExtensionAndName()
    {
        FileEntry[] entries =
        [
            CreateEntry("a.TXT"),
            CreateEntry("b.md"),
            CreateEntry("c.txt"),
            CreateEntry("z.txt")
        ];

        var result = FileSorter.Sort(
            entries,
            new SortOptions(SortKey.Type, Descending: true, Top: null));

        Assert.Equal(["z.txt", "c.txt", "a.TXT", "b.md"], result.Select(entry => entry.Name));
    }

    [Fact]
    public void Sort_Ties_AreBrokenByFullPath_SoRunsAreStable()
    {
        var second = CreateEntry(Path.Combine("root", "b.txt"), size: 10);
        var first = CreateEntry(Path.Combine("root", "a.txt"), size: 10);

        var result = FileSorter.Sort(
            [second, first],
            new SortOptions(SortKey.Size, Descending: false, Top: null));

        Assert.Equal(["a.txt", "b.txt"], result.Select(entry => entry.Name));
    }

    [Fact]
    public void Sort_TopLargerThanFileCount_ReturnsAllSortedEntries()
    {
        var entries = new[]
        {
            CreateEntry("b.txt", size: 20),
            CreateEntry("a.txt", size: 10)
        };

        var result = FileSorter.Sort(
            entries,
            new SortOptions(SortKey.Size, Descending: false, Top: 5));

        Assert.Equal(["a.txt", "b.txt"], result.Select(entry => entry.Name));
    }

    [Fact]
    public void Sort_EmptyList_ReturnsNoEntries()
    {
        var result = FileSorter.Sort(
            Array.Empty<FileEntry>(),
            new SortOptions(SortKey.Size, Descending: false, Top: null));

        Assert.Empty(result);
    }

    [Fact]
    public void Sort_TopIsAppliedBeforeGrouping()
    {
        var firstFolder = Path.Combine("root", "first");
        var secondFolder = Path.Combine("root", "second");
        var entries = new[]
        {
            CreateEntry(Path.Combine(firstFolder, "small.txt"), size: 10),
            CreateEntry(Path.Combine(secondFolder, "largest.txt"), size: 30),
            CreateEntry(Path.Combine(firstFolder, "medium.txt"), size: 20)
        };

        var sorted = FileSorter.Sort(
            entries,
            new SortOptions(SortKey.Size, Descending: true, Top: 2));
        var groups = new global::Shred.Core.FileHandler.FileHandler().GroupByFolder(sorted);

        Assert.Equal(2, groups.Sum(group => group.Count()));
        Assert.Equal(
            ["largest.txt", "medium.txt"],
            groups.SelectMany(group => group).Select(entry => entry.Name).OrderBy(name => name));
    }

    private static FileEntry CreateEntry(
        string path,
        long size = 0,
        DateTime? touched = null,
        DateTime? created = null)
    {
        var stamp = touched ?? DateTime.UnixEpoch;
        return new FileEntry(
            path,
            Path.GetFileName(path),
            Path.GetExtension(path),
            size,
            created ?? stamp,
            stamp,
            stamp);
    }
}
