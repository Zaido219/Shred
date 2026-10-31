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

            var entries = new FileScanner().Scan(directory.FullName).ToList();

            Assert.Equal(2, entries.Count);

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
            var entries = new FileScanner().Scan(directory.FullName).ToList();

            Assert.Empty(entries);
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
            var entries = new FileScanner()
                .Scan(directory.FullName, new ScanOptions { IncludeHidden = true })
                .ToList();

            Assert.Equal("hidden.txt", Assert.Single(entries).Name);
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
            var entries = new FileScanner().Scan(directory.FullName).ToList();

            Assert.Empty(entries);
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
            var entries = new FileScanner()
                .Scan(directory.FullName, new ScanOptions { IncludeSystem = true })
                .ToList();

            Assert.Equal("system.txt", Assert.Single(entries).Name);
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
            () => scanner.Scan(null!).ToList());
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

            var entries = new FileScanner().Scan(root.FullName).ToList();

            Assert.Equal("inside.txt", Assert.Single(entries).Name);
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

            var entries = new FileScanner().Scan(linkPath).ToList();

            Assert.Empty(entries);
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

            var entries = new FileScanner().Scan(root.FullName).ToList();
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
