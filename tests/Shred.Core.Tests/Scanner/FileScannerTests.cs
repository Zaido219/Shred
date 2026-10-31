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

            var entry = Assert.Single(entries);
            Assert.Equal(filePath, entry.Path);
            Assert.Equal("report.txt", entry.Name);
            Assert.Equal(".txt", entry.Extension);
            Assert.Equal(5, entry.SizeBytes);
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
