using Shred.Core.Models;
using Shred.Core.Suggestions;

namespace Shred.Core.Tests;

public class LargeFileRuleTests
{
    [Fact]
    public void Evaluate_MatchesOnlyFilesLargerThanConfiguredThreshold()
    {
        long threshold = 1L << 30;
        var rule = new LargeFileRule(new SuggestionOptions { largeFileSize = threshold });

        Assert.Null(rule.Evaluate(CreateEntry(threshold - 1)));
        Assert.Null(rule.Evaluate(CreateEntry(threshold)));

        var reason = rule.Evaluate(CreateEntry(threshold + 1));

        Assert.NotNull(reason);
        Assert.Equal("large", reason.RuleId);
        Assert.Equal(1, reason.Weight);
    }

    [Fact]
    public void Evaluate_ReturnsNullForOrdinaryFileSize()
    {
        var rule = new LargeFileRule(new SuggestionOptions());

        Assert.Null(rule.Evaluate(CreateEntry(1024)));
    }

    private static FileEntry CreateEntry(long sizeBytes)
    {
        var timestamp = DateTime.UnixEpoch;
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
