using Shred.Core.Models;
using Shred.Core.Suggestions;

namespace Shred.Core.Tests;

public class SuggestionEngineTests
{
    [Fact]
    public void Suggest_ClassifiesFilesAroundRecentWindowCutoff()
    {
        var now = new DateTimeOffset(2025, 1, 31, 12, 0, 0, TimeSpan.Zero);
        var cutoff = now.AddDays(-30);
        var entries = new[]
        {
            CreateEntry("before.tmp", 1, cutoff.AddTicks(-1).UtcDateTime),
            CreateEntry("at.tmp", 2, cutoff.UtcDateTime),
            CreateEntry("after.tmp", 3, cutoff.AddTicks(1).UtcDateTime)
        };
        var engine = CreateEngine(now, new SuggestionOptions
        {
            recentWindowDays = 30,
            minimumConfidence = Confidence.Low
        });

        var suggestions = engine.Suggest(new ScanResult { Entries = entries.ToList() });

        var before = Assert.Single(suggestions, item => item.FileEntry.Name == "before.tmp");
        var at = Assert.Single(suggestions, item => item.FileEntry.Name == "at.tmp");
        var after = Assert.Single(suggestions, item => item.FileEntry.Name == "after.tmp");
        Assert.Equal(Tier.Established, before.tier);
        Assert.Equal(Tier.Recent, at.tier);
        Assert.Equal(Tier.Recent, after.tier);
    }

    [Fact]
    public void Suggest_MapsScoresToConfidenceAndDropsFilesWithoutReasons()
    {
        var now = new DateTimeOffset(2025, 1, 31, 12, 0, 0, TimeSpan.Zero);
        var entries = CreateConfidenceEntries(now.AddDays(-31).UtcDateTime);
        var engine = CreateEngine(now, new SuggestionOptions
        {
            minimumConfidence = Confidence.Low
        });

        var suggestions = engine.Suggest(new ScanResult { Entries = entries });

        var low = Assert.Single(suggestions, item => item.FileEntry.Name == "installer.iso");
        var medium = Assert.Single(suggestions, item => item.FileEntry.Name == "partial.tmp");
        var high = Assert.Single(suggestions, item => item.FileEntry.Name == "report (1).tmp");

        Assert.Equal(2, low.TotalScore);
        Assert.Equal(Confidence.Low, low.confidence);
        Assert.Equal(3, medium.TotalScore);
        Assert.Equal(Confidence.Medium, medium.confidence);
        Assert.Equal(5, high.TotalScore);
        Assert.Equal(Confidence.High, high.confidence);
        Assert.Equal(high.Reasons.Sum(reason => reason.Weight), high.TotalScore);
        Assert.DoesNotContain(suggestions, item => item.FileEntry.Name == "ordinary.txt");
    }

    [Fact]
    public void Suggest_FiltersSuggestionsBelowMinimumConfidence()
    {
        var now = new DateTimeOffset(2025, 1, 31, 12, 0, 0, TimeSpan.Zero);
        var entries = CreateConfidenceEntries(now.AddDays(-31).UtcDateTime);
        var engine = CreateEngine(now, new SuggestionOptions
        {
            minimumConfidence = Confidence.Medium
        });

        var suggestions = engine.Suggest(new ScanResult { Entries = entries });

        Assert.DoesNotContain(suggestions, item => item.FileEntry.Name == "installer.iso");
        Assert.Contains(suggestions, item => item.FileEntry.Name == "partial.tmp");
        Assert.Contains(suggestions, item => item.FileEntry.Name == "report (1).tmp");
    }

    [Fact]
    public void Suggest_OrdersEstablishedFirstThenScoreAndPath()
    {
        var now = new DateTimeOffset(2025, 1, 31, 12, 0, 0, TimeSpan.Zero);
        var establishedDate = now.AddDays(-31).UtcDateTime;
        var recentDate = now.AddDays(-2).UtcDateTime;
        var entries = new[]
        {
            CreateEntry("recent.tmp", 1, recentDate),
            CreateEntry("z-established.tmp", 1, establishedDate),
            CreateEntry("a-established.exe", 1, establishedDate),
            CreateEntry("a-established.tmp", 1, establishedDate)
        };
        var engine = CreateEngine(now, new SuggestionOptions
        {
            minimumConfidence = Confidence.Low
        });

        var suggestions = engine.Suggest(new ScanResult { Entries = entries.ToList() });

        Assert.Equal(
            new[] { "a-established.tmp", "z-established.tmp", "a-established.exe", "recent.tmp" },
            suggestions.Select(suggestion => suggestion.FileEntry.Name));
        Assert.Equal(
            new[] { 3, 3, 2, 3 },
            suggestions.Select(suggestion => suggestion.TotalScore));
        Assert.Equal(
            suggestions.Select(suggestion => suggestion.FileEntry.Path),
            engine.Suggest(new ScanResult { Entries = entries.Reverse().ToList() })
                .Select(suggestion => suggestion.FileEntry.Path));
    }

    [Fact]
    public void Suggest_AppliesAgeAndSizeRulesOnlyToEstablishedFiles()
    {
        var now = new DateTimeOffset(2025, 1, 31, 12, 0, 0, TimeSpan.Zero);
        var old = now.AddDays(-200).UtcDateTime;
        var recent = now.AddDays(-2).UtcDateTime;
        var entries = new[]
        {
            CreateEntry("old.bin", 11, old),
            CreateEntry("recent.tmp", 11, recent, old)
        };
        var engine = CreateEngine(now, new SuggestionOptions
        {
            staleDays = 1,
            largeFileSize = 10,
            minimumConfidence = Confidence.Low
        });

        var suggestions = engine.Suggest(new ScanResult { Entries = entries.ToList() });

        var established = Assert.Single(suggestions, item => item.FileEntry.Name == "old.bin");
        var recentSuggestion = Assert.Single(suggestions, item => item.FileEntry.Name == "recent.tmp");
        Assert.Equal(new[] { "large", "stale" }, established.Reasons.Select(reason => reason.RuleId));
        Assert.Equal(new[] { "temp" }, recentSuggestion.Reasons.Select(reason => reason.RuleId));
        Assert.Equal(Tier.Established, established.tier);
        Assert.Equal(Tier.Recent, recentSuggestion.tier);
    }

    [Fact]
    public void Suggest_AppliesDuplicateRuleWithinEachTier()
    {
        string directory = CreateTemporaryDirectory();

        try
        {
            string establishedKeeperPath = Path.Combine(directory, "established-keeper.bin");
            string establishedDuplicatePath = Path.Combine(directory, "established-duplicate.bin");
            string recentKeeperPath = Path.Combine(directory, "recent-keeper.bin");
            string recentDuplicatePath = Path.Combine(directory, "recent-duplicate.bin");

            File.WriteAllBytes(establishedKeeperPath, [1, 2, 3]);
            File.WriteAllBytes(establishedDuplicatePath, [1, 2, 3]);
            File.WriteAllBytes(recentKeeperPath, [1, 2, 3]);
            File.WriteAllBytes(recentDuplicatePath, [1, 2, 3]);

            var now = new DateTimeOffset(2025, 1, 31, 12, 0, 0, TimeSpan.Zero);
            var entries = new[]
            {
                CreateExistingEntry(establishedDuplicatePath, now.AddDays(-39).UtcDateTime),
                CreateExistingEntry(recentDuplicatePath, now.AddDays(-4).UtcDateTime),
                CreateExistingEntry(establishedKeeperPath, now.AddDays(-40).UtcDateTime),
                CreateExistingEntry(recentKeeperPath, now.AddDays(-5).UtcDateTime)
            };
            var engine = CreateEngine(now, new SuggestionOptions
            {
                minimumConfidence = Confidence.Low
            });

            var suggestions = engine.Suggest(new ScanResult { Entries = entries.ToList() });

            var establishedDuplicate = Assert.Single(
                suggestions,
                item => item.FileEntry.Path == establishedDuplicatePath);
            var recentDuplicate = Assert.Single(
                suggestions,
                item => item.FileEntry.Path == recentDuplicatePath);

            Assert.DoesNotContain(suggestions, item => item.FileEntry.Path == establishedKeeperPath);
            Assert.DoesNotContain(suggestions, item => item.FileEntry.Path == recentKeeperPath);
            Assert.Equal(Tier.Established, establishedDuplicate.tier);
            Assert.Equal(Tier.Recent, recentDuplicate.tier);
            Assert.Contains(establishedKeeperPath, establishedDuplicate.Reasons.Single().Text);
            Assert.Contains(recentKeeperPath, recentDuplicate.Reasons.Single().Text);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static List<FileEntry> CreateConfidenceEntries(DateTime createdUtc)
    {
        return
        [
            CreateEntry("installer.iso", 1, createdUtc),
            CreateEntry("partial.tmp", 2, createdUtc),
            CreateEntry("report (1).tmp", 3, createdUtc),
            CreateEntry("ordinary.txt", 4, createdUtc)
        ];
    }

    private static FileEntry CreateEntry(
        string name,
        long sizeBytes,
        DateTime createdUtc,
        DateTime? modifiedUtc = null)
    {
        string path = Path.Combine("test", name);
        DateTime modified = modifiedUtc ?? createdUtc;

        return new FileEntry(
            path,
            name,
            Path.GetExtension(name),
            sizeBytes,
            createdUtc,
            modified,
            modified);
    }

    private static FileEntry CreateExistingEntry(string path, DateTime createdUtc)
    {
        return FileEntry.FromFileInfo(new FileInfo(path)) with
        {
            CreatedUtc = createdUtc,
            ModifiedUtc = createdUtc,
            AccessedUtc = createdUtc
        };
    }

    private static SuggestionEngine CreateEngine(DateTimeOffset now, SuggestionOptions options)
    {
        return new SuggestionEngine(options, new FixedTimeProvider(now));
    }

    private static string CreateTemporaryDirectory()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"Shred-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        return directory;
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
