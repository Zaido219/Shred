using Shred.Core.FileHandler;
using Shred.Core.Models;
using Shred.Core.Scanner;

namespace Shred.Core.Tests;

public class FileHandlerTests
{
    [Fact]
    public void GroupByFolder_GroupsScannedEntriesByParentFolder()
    {
        var firstFolder = Path.Combine("root", "first");
        var secondFolder = Path.Combine("root", "second");
        var scanner = new StubFileScanner(
            CreateEntry(Path.Combine(firstFolder, "one.txt")),
            CreateEntry(Path.Combine(firstFolder, "two.txt")),
            CreateEntry(Path.Combine(secondFolder, "three.txt")));
        var handler = new global::Shred.Core.FileHandler.FileHandler(scanner);

        var groups = handler.GroupByFolder("root", new ScanOptions()).ToDictionary(group => group.Key);

        Assert.Equal(2, groups.Count);
        Assert.Equal(
            new[] { "one.txt", "two.txt" },
            groups[firstFolder].Select(entry => entry.Name).OrderBy(name => name));
        Assert.Equal(
            new[] { "three.txt" },
            groups[secondFolder].Select(entry => entry.Name));
        Assert.Equal("root", scanner.DirectoryPath);
    }

    private static FileEntry CreateEntry(string path) => new(
        path,
        Path.GetFileName(path),
        Path.GetExtension(path),
        0,
        DateTime.UnixEpoch,
        DateTime.UnixEpoch,
        DateTime.UnixEpoch);

    private sealed class StubFileScanner(params FileEntry[] entries) : IFileScanner
    {
        public string? DirectoryPath { get; private set; }

        public ScanResult Scan(string directoryPath, ScanOptions scanOptions)
        {
            DirectoryPath = directoryPath;
            return new ScanResult
            {
                Entries = entries.ToList()
            };
        }
    }
}
