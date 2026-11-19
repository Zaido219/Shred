using Shred.Core.Models;
using Shred.Core.Suggestions;

namespace Shred.Core.Tests;

public class SuggestionEngineTests
{
    [Fact]
    public void Orchestrate_ClassifiesFilesAroundRecentWindowCutoff()
    {
        var now = new DateTimeOffset(2025, 1, 31, 12, 0, 0, TimeSpan.Zero);
        var cutoff = now.AddDays(-30);
        var justBeforeCutoff = CreateEntry("before.txt", cutoff.AddTicks(-1).UtcDateTime);
        var exactlyAtCutoff = CreateEntry("at.txt", cutoff.UtcDateTime);
        var justAfterCutoff = CreateEntry("after.txt", cutoff.AddTicks(1).UtcDateTime);
        var scanResult = new ScanResult
        {
            Entries = [justBeforeCutoff, exactlyAtCutoff, justAfterCutoff]
        };
        var engine = new SuggestionEngine(
            new SuggestionOptions { recentWindowDays = 30 },
            new FixedTimeProvider(now));

        var result = engine.Orchestrate(scanResult);

        Assert.Equal(["before.txt"], result.EstablishedFiles.Select(file => file.Name));
        Assert.Equal(
            ["at.txt", "after.txt"],
            result.RecentFiles.Select(file => file.Name));
    }

    private static FileEntry CreateEntry(string name, DateTime createdUtc)
    {
        return new FileEntry(
            Path.Combine("test", name),
            name,
            Path.GetExtension(name),
            0,
            createdUtc,
            createdUtc,
            createdUtc);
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
