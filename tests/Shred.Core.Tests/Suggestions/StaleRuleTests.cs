using Shred.Core.Models;
using Shred.Core.Suggestions;

namespace Shred.Core.Tests;

public class StaleRuleTests
{
    [Fact]
    public void Evaluate_MatchesAtAndBeforeCutoffButNotAfterIt()
    {
        var now = new DateTimeOffset(2025, 1, 31, 12, 0, 0, TimeSpan.Zero);
        var cutoff = now.AddDays(-180).UtcDateTime;
        var rule = new StaleRule(
            new SuggestionOptions { staleDays = 180 },
            new FixedTimeProvider(now));

        var beforeCutoff = rule.Evaluate(CreateEntry(cutoff.AddTicks(-1)));
        var atCutoff = rule.Evaluate(CreateEntry(cutoff));
        var afterCutoff = rule.Evaluate(CreateEntry(cutoff.AddTicks(1)));

        AssertReason(beforeCutoff);
        AssertReason(atCutoff);
        Assert.Null(afterCutoff);
    }

    [Fact]
    public void Evaluate_ReturnsNullForRecentlyTouchedFile()
    {
        var now = new DateTimeOffset(2025, 1, 31, 12, 0, 0, TimeSpan.Zero);
        var rule = new StaleRule(
            new SuggestionOptions { staleDays = 180 },
            new FixedTimeProvider(now));

        Assert.Null(rule.Evaluate(CreateEntry(now.UtcDateTime)));
    }

    private static FileEntry CreateEntry(DateTime lastTouchedUtc) =>
        new(
            Path.Combine("test", "document.txt"),
            "document.txt",
            ".txt",
            1,
            lastTouchedUtc,
            lastTouchedUtc,
            lastTouchedUtc);

    private static void AssertReason(Reason? reason)
    {
        Assert.NotNull(reason);
        Assert.Equal("stale", reason.RuleId);
        Assert.Equal(1, reason.Weight);
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow)
        {
            _utcNow = utcNow;
        }

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }
}
