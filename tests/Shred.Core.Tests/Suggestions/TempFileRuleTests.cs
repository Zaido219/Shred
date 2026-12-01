using Shred.Core.Models;
using Shred.Core.Suggestions;

namespace Shred.Core.Tests;

public class TempFileRuleTests
{
    [Theory]
    [InlineData("archive.tmp")]
    [InlineData("download.crdownload")]
    [InlineData("partial.part")]
    [InlineData("archive.TMP")]
    public void Evaluate_ReturnsTemporaryReasonForKnownExtensions(string name)
    {
        var rule = new TempFileRule();

        var reason = rule.Evaluate(CreateEntry(name));

        Assert.NotNull(reason);
        Assert.Equal("temp", reason.RuleId);
        Assert.Equal("Temporary File", reason.Text);
        Assert.Equal(3, reason.Weight);
    }

    [Fact]
    public void Evaluate_ReturnsNullForUnknownExtension()
    {
        var rule = new TempFileRule();

        var reason = rule.Evaluate(CreateEntry("document.txt"));

        Assert.Null(reason);
    }

    [Theory]
    [InlineData("archive.tm")]
    [InlineData("download.crdownloadx")]
    [InlineData("partial.par")]
    [InlineData("document.txt")]
    public void Evaluate_ReturnsNullForNearMissAndOrdinaryExtensions(string name)
    {
        Assert.Null(new TempFileRule().Evaluate(CreateEntry(name)));
    }

    private static FileEntry CreateEntry(string name)
    {
        var timestamp = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        return new FileEntry(
            Path.Combine("test", name),
            name,
            Path.GetExtension(name),
            100,
            timestamp,
            timestamp,
            timestamp);
    }
}
