using Shred.Core.Models;
using Shred.Core.Suggestions;

namespace Shred.Core.Tests;

public class ZeroByteRuleTests
{
    [Fact]
    public void Evaluate_ReturnsReasonForZeroByteFile()
    {
        var rule = new ZeroByteRule();

        var reason = rule.Evaluate(CreateEntry(0));

        Assert.NotNull(reason);
        Assert.Equal("zero-bytes", reason.RuleId);
        Assert.Equal("Zero Bytes", reason.Text);
        Assert.Equal(2, reason.Weight);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Evaluate_ReturnsNullForNonZeroByteFile(long sizeBytes)
    {
        var rule = new ZeroByteRule();

        var reason = rule.Evaluate(CreateEntry(sizeBytes));

        Assert.Null(reason);
    }

    private static FileEntry CreateEntry(long sizeBytes)
    {
        var timestamp = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        return new FileEntry(
            Path.Combine("test", "document.bin"),
            "document.bin",
            ".bin",
            sizeBytes,
            timestamp,
            timestamp,
            timestamp);
    }
}
