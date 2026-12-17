using Shred.Core.Models;
using Shred.Core.Scanner;

namespace Shred.Core.Tests;

public class FileScannerTests
{
    [Fact]
    public void Scan_ReturnsFileEntriesForFilesInDirectory()
    {
        var directory = Directory.CreateTempSubdirectory();

        try
        {
            var filePath = Path.Combine(directory.FullName, "report.txt");
            File.WriteAllText(filePath, "hello");

            var nestedDirectory = Directory.CreateDirectory(
                Path.Combine(directory.FullName, "nested"));
            File.WriteAllText(Path.Combine(nestedDirectory.FullName, "other.txt"), "nested");

            var result = new FileScanner().Scan(directory.FullName);
            var entries = result.Entries;

            Assert.Equal(2, entries.Count);
            Assert.Empty(result.SkippedFiles);
            Assert.Equal(0, result.SkippedCount);

            var entry = Assert.Single(entries, item => item.Name == "report.txt");
            Assert.Equal(filePath, entry.Path);
            Assert.Equal(".txt", entry.Extension);
            Assert.Equal(5, entry.SizeBytes);
            Assert.Contains(entries, item => item.Name == "other.txt");
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void Scan_SkipsHiddenFilesByDefault()
    {
        var (directory, filePath) = CreateAttributedFile("hidden.txt", FileAttributes.Hidden);

        try
        {
            var result = new FileScanner().Scan(directory.FullName);

            Assert.Empty(result.Entries);
        }
        finally
        {
            DeleteDirectory(directory, filePath);
        }
    }

    [Fact]
    public void Scan_IncludesHiddenFilesWhenRequested()
    {
        var (directory, filePath) = CreateAttributedFile("hidden.txt", FileAttributes.Hidden);

        try
        {
            var result = new FileScanner()
                .Scan(directory.FullName, new ScanOptions { IncludeHidden = true });

            Assert.Equal("hidden.txt", Assert.Single(result.Entries).Name);
        }
        finally
        {
            DeleteDirectory(directory, filePath);
        }
    }

    [Fact]
    public void Scan_SkipsSystemFilesByDefault()
    {
        var (directory, filePath) = CreateAttributedFile("system.txt", FileAttributes.System);

        try
        {
            var result = new FileScanner().Scan(directory.FullName);

            Assert.Empty(result.Entries);
        }
        finally
        {
            DeleteDirectory(directory, filePath);
        }
    }

    [Fact]
    public void Scan_IncludesSystemFilesWhenRequested()
    {
        var (directory, filePath) = CreateAttributedFile("system.txt", FileAttributes.System);

        try
        {
            var result = new FileScanner()
                .Scan(directory.FullName, new ScanOptions { IncludeSystem = true });

            Assert.Equal("system.txt", Assert.Single(result.Entries).Name);
        }
        finally
        {
            DeleteDirectory(directory, filePath);
        }
    }

    [Fact]
    public void Scan_ThrowsWhenDirectoryPathIsNull()
    {
        var scanner = new FileScanner();

        Assert.Throws<ArgumentNullException>(
            () => scanner.Scan(null!));
    }

    [Fact]
    public void Scan_ReturnsEmptyResultWhenRootDoesNotExist()
    {
        var missingRoot = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString("N"));

        var result = new FileScanner().Scan(missingRoot);

        Assert.Empty(result.Entries);
        Assert.Empty(result.SkippedFiles);
        Assert.Equal(0, result.SkippedCount);
    }

    [Fact]
    public void Scan_SkipsReparsePointDirectories()
    {
        var root = Directory.CreateTempSubdirectory();
        var target = Directory.CreateTempSubdirectory();
        var linkPath = Path.Combine(root.FullName, "linked");

        try
        {
            File.WriteAllText(Path.Combine(root.FullName, "inside.txt"), "inside");
            File.WriteAllText(Path.Combine(target.FullName, "outside.txt"), "outside");
            Directory.CreateSymbolicLink(linkPath, target.FullName);

            var result = new FileScanner().Scan(root.FullName);

            Assert.Equal("inside.txt", Assert.Single(result.Entries).Name);
        }
        finally
        {
            if (Directory.Exists(linkPath))
            {
                Directory.Delete(linkPath);
            }

            root.Delete(recursive: true);
            target.Delete(recursive: true);
        }
    }

    [Fact]
    public void Scan_SkipsReparsePointRoot()
    {
        var parent = Directory.CreateTempSubdirectory();
        var target = Directory.CreateTempSubdirectory();
        var linkPath = Path.Combine(parent.FullName, "linked-root");

        try
        {
            File.WriteAllText(Path.Combine(target.FullName, "outside.txt"), "outside");
            Directory.CreateSymbolicLink(linkPath, target.FullName);

            var result = new FileScanner().Scan(linkPath);

            Assert.Empty(result.Entries);
        }
        finally
        {
            if (Directory.Exists(linkPath))
            {
                Directory.Delete(linkPath);
            }

            parent.Delete(recursive: true);
            target.Delete(recursive: true);
        }
    }

    [Fact]
    public void Scan_SkipsIgnoredDirectoriesAndScansOtherSubdirectories()
    {
        var root = Directory.CreateTempSubdirectory();

        try
        {
            File.WriteAllText(Path.Combine(root.FullName, "root.txt"), "root");

            var normalDirectory = Directory.CreateDirectory(
                Path.Combine(root.FullName, "normal"));
            File.WriteAllText(
                Path.Combine(normalDirectory.FullName, "kept.txt"),
                "kept");

            var binDirectory = Directory.CreateDirectory(
                Path.Combine(root.FullName, "bin"));
            File.WriteAllText(
                Path.Combine(binDirectory.FullName, "ignored-bin.txt"),
                "ignored");

            var gitDirectory = Directory.CreateDirectory(
                Path.Combine(root.FullName, ".GIT"));
            File.WriteAllText(
                Path.Combine(gitDirectory.FullName, "ignored-git.txt"),
                "ignored");

            var result = new FileScanner().Scan(root.FullName);
            var entries = result.Entries;
            var names = entries.Select(entry => entry.Name).ToHashSet();

            Assert.Equal(2, names.Count);
            Assert.Contains("root.txt", names);
            Assert.Contains("kept.txt", names);
            Assert.DoesNotContain("ignored-bin.txt", names);
            Assert.DoesNotContain("ignored-git.txt", names);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public void Scan_ReportsProgressInBatchesRatherThanPerFile()
    {
        var root = Directory.CreateTempSubdirectory();

        try
        {
            for (var i = 0; i < 250; i++)
            {
                File.WriteAllText(Path.Combine(root.FullName, $"file_{i:000}.txt"), "x");
            }

            var reports = new List<ScanProgress>();
            var progress = new SynchronousProgress<ScanProgress>(reports.Add);

            var result = new FileScanner().Scan(root.FullName, progress: progress);

            Assert.Equal(250, result.Entries.Count);
            Assert.InRange(reports.Count, 2, 5);
            Assert.Equal(new ScanProgress(250, 0), reports[^1]);
            Assert.Equal(reports.OrderBy(report => report.ScannedFiles), reports);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    private sealed class SynchronousProgress<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }

    private static (DirectoryInfo Directory, string FilePath) CreateAttributedFile(
        string fileName,
        FileAttributes attribute)
    {
        var directory = Directory.CreateTempSubdirectory();
        var filePath = Path.Combine(directory.FullName, fileName);
        File.WriteAllText(filePath, "test");
        File.SetAttributes(filePath, File.GetAttributes(filePath) | attribute);

        return (directory, filePath);
    }

    private static void DeleteDirectory(DirectoryInfo directory, string filePath)
    {
        if (File.Exists(filePath))
        {
            File.SetAttributes(filePath, FileAttributes.Normal);
        }

        directory.Delete(recursive: true);
    }
}
