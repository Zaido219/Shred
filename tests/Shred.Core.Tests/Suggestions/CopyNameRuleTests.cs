using Shred.Core.Models;
using Shred.Core.Suggestions;

namespace Shred.Core.Tests;

public class CopyNameRuleTests
{
    [Theory]
    [InlineData("report (1).pdf")]
    [InlineData("report - Copy.pdf")]
    [InlineData("report - copy.pdf")]
    [InlineData("report - Copy (2).pdf")]
    public void Evaluate_ReturnsReasonForCopyLikeName(string name)
    {
        var rule = new CopyNameRule();

        var reason = rule.Evaluate(CreateEntry(name));

        Assert.NotNull(reason);
        Assert.Equal("copy", reason.RuleId);
        Assert.Equal("Filename resembles a copy", reason.Text);
        Assert.Equal(2, reason.Weight);
    }

    [Fact]
    public void Evaluate_ReturnsNullForOrdinaryName()
    {
        var rule = new CopyNameRule();

        var reason = rule.Evaluate(CreateEntry("report.pdf"));

        Assert.Null(reason);
    }

    [Theory]
    [InlineData("report (x).pdf")]
    [InlineData("report-Copy.pdf")]
    [InlineData("report - Copycat.pdf")]
    [InlineData("report.pdf.bak")]
    public void Evaluate_ReturnsNullForNamesThatAlmostMatchCopyPatterns(string name)
    {
        Assert.Null(new CopyNameRule().Evaluate(CreateEntry(name)));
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
