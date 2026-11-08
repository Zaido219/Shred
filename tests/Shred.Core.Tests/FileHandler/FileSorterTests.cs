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

    private static FileEntry CreateEntry(string path, long size = 0, DateTime? touched = null)
    {
        var stamp = touched ?? DateTime.UnixEpoch;
        return new FileEntry(
            path,
            Path.GetFileName(path),
            Path.GetExtension(path),
            size,
            stamp,
            stamp,
            stamp);
    }
}
