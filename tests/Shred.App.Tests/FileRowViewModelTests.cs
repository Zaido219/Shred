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

    [Fact]
    public void IsSelected_RaisesPropertyChanged()
    {
        var row = new FileRowViewModel(CreateFile(@"C:\files\report.pdf", 2048, DateTime.UnixEpoch));
        var changedProperties = new List<string?>();
        row.PropertyChanged += (_, e) => changedProperties.Add(e.PropertyName);

        Assert.False(row.IsSelected);

        row.IsSelected = true;

        Assert.True(row.IsSelected);
        Assert.Contains(nameof(FileRowViewModel.IsSelected), changedProperties);
    }

    [Fact]
    public void SuggestionConstructor_CopiesTierConfidenceAndReasons()
    {
        var file = CreateFile(@"C:\files\report (1).pdf", 2048, DateTime.UnixEpoch);
        var suggestion = new Suggestion(file)
        {
            tier = Tier.Recent,
            confidence = Confidence.High,
            Reasons =
            [
                new Reason { RuleId = "copy-name", Text = "Copy-named file", Weight = 2 },
                new Reason { RuleId = "duplicate", Text = "Exact duplicate", Weight = 3 }
            ]
        };

        var row = new FileRowViewModel(suggestion);

        Assert.Equal("report (1).pdf", row.Name);
        Assert.Equal(@"C:\files", row.Folder);
        Assert.Equal(Tier.Recent, row.Tier);
        Assert.Equal("Recent", row.GroupName);
        Assert.Equal(Confidence.High, row.Confidence);
        Assert.Equal("High", row.DisplayConfidence);
        Assert.True(row.HasReasons);
        Assert.Equal(new[] { "copy-name", "duplicate" }, row.Reasons.Select(reason => reason.RuleId));
        Assert.Contains("Copy-named file", row.ReasonsText);
        Assert.Contains("Exact duplicate", row.ReasonsText);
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
