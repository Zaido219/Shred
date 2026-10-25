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
}
