using Shred.Core.Models;

namespace Shred.App.Tests;

public class FileRowViewModelTests
{
    [Fact]
    public void Constructor_CopiesNameFolderAndFormatsDate()
    {
        var modified = new DateTime(2026, 12, 17, 10, 30, 0, DateTimeKind.Utc);
        var file = CreateFile(@"C:\Users\you\Downloads\report.pdf", 1024, modified);

        var row = new FileRowViewModel(file);

        Assert.Equal("report.pdf", row.Name);
        Assert.Equal(@"C:\Users\you\Downloads", row.Folder);
        Assert.Equal("2026-12-17", row.DisplayDate);
    }

    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(1023, "1023 B")]
    [InlineData(1024, "1.00 KB")]
    [InlineData(1536, "1.50 KB")]
    [InlineData(1024L * 1024L, "1.00 MB")]
    [InlineData(1024L * 1024L * 1024L, "1.00 GB")]
    public void Constructor_FormatsSizeForDisplay(long sizeBytes, string expected)
    {
        var file = CreateFile(@"C:\files\file.bin", sizeBytes, DateTime.UnixEpoch);

        var row = new FileRowViewModel(file);

        Assert.Equal(expected, row.DisplaySize);
    }

    private static FileEntry CreateFile(string path, long sizeBytes, DateTime modifiedUtc) => new(
        path,
        Path.GetFileName(path),
        Path.GetExtension(path),
        sizeBytes,
        DateTime.UnixEpoch,
        modifiedUtc,
        DateTime.UnixEpoch);
}
