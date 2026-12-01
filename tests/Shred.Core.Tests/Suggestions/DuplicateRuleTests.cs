using Shred.Core.Models;
using Shred.Core.Suggestions;

namespace Shred.Core.Tests;

public class DuplicateRuleTests
{
    [Fact]
    public void FindDuplicates_KeepsOldestAndNamesItInDuplicateReason()
    {
        string directory = CreateTemporaryDirectory();

        try
        {
            string oldestPath = Path.Combine(directory, "oldest.bin");
            string newerPath = Path.Combine(directory, "newer.bin");
            string differentPath = Path.Combine(directory, "different.bin");

            File.WriteAllBytes(oldestPath, [1, 2, 3]);
            File.WriteAllBytes(newerPath, [1, 2, 3]);
            File.WriteAllBytes(differentPath, [4, 5, 6]);

            var oldestTime = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var newerTime = oldestTime.AddDays(1);
            var entries = new[]
            {
                CreateEntry(newerPath, newerTime),
                CreateEntry(differentPath, oldestTime.AddDays(-1)),
                CreateEntry(oldestPath, oldestTime)
            };
            var skippedFiles = new List<SkippedFile>();

            var duplicates = DuplicateRule.FindDuplicates(entries, skippedFiles);

            var duplicate = Assert.Single(duplicates);
            Assert.Equal(newerPath, duplicate.File.Path);
            Assert.Equal("duplicate", duplicate.Reason.RuleId);
            Assert.Contains(oldestPath, duplicate.Reason.Text);
            Assert.Equal(3, duplicate.Reason.Weight);
            Assert.DoesNotContain(duplicates, item => item.File.Path == differentPath);
            Assert.Empty(skippedFiles);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void FindDuplicates_UsesPathToBreakCreatedTimeTies()
    {
        string directory = CreateTemporaryDirectory();

        try
        {
            string firstPath = Path.Combine(directory, "a.bin");
            string secondPath = Path.Combine(directory, "b.bin");
            File.WriteAllBytes(firstPath, [1, 2, 3]);
            File.WriteAllBytes(secondPath, [1, 2, 3]);

            var sameTime = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var entries = new[]
            {
                CreateEntry(secondPath, sameTime),
                CreateEntry(firstPath, sameTime)
            };

            var duplicates = DuplicateRule.FindDuplicates(entries, new List<SkippedFile>());

            var duplicate = Assert.Single(duplicates);
            Assert.Equal(secondPath, duplicate.File.Path);
            Assert.Contains(firstPath, duplicate.Reason.Text);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void FindDuplicates_KeepsExactlyOneOfThreeIdenticalFiles()
    {
        string directory = CreateTemporaryDirectory();

        try
        {
            string oldestPath = Path.Combine(directory, "oldest.bin");
            string middlePath = Path.Combine(directory, "middle.bin");
            string newestPath = Path.Combine(directory, "newest.bin");
            File.WriteAllBytes(oldestPath, [1, 2, 3]);
            File.WriteAllBytes(middlePath, [1, 2, 3]);
            File.WriteAllBytes(newestPath, [1, 2, 3]);

            var oldestTime = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var entries = new[]
            {
                CreateEntry(newestPath, oldestTime.AddDays(2)),
                CreateEntry(middlePath, oldestTime.AddDays(1)),
                CreateEntry(oldestPath, oldestTime)
            };

            var duplicates = DuplicateRule.FindDuplicates(entries, new List<SkippedFile>());

            Assert.Equal(2, duplicates.Count);
            Assert.DoesNotContain(duplicates, duplicate => duplicate.File.Path == oldestPath);
            Assert.All(duplicates, duplicate => Assert.Contains(oldestPath, duplicate.Reason.Text));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void FindDuplicates_DoesNotFlagSameSizeFilesWithDifferentContents()
    {
        string directory = CreateTemporaryDirectory();

        try
        {
            string firstPath = Path.Combine(directory, "first.bin");
            string secondPath = Path.Combine(directory, "second.bin");
            File.WriteAllBytes(firstPath, [1, 2, 3]);
            File.WriteAllBytes(secondPath, [4, 5, 6]);

            var timestamp = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var entries = new[]
            {
                CreateEntry(firstPath, timestamp),
                CreateEntry(secondPath, timestamp.AddDays(1))
            };

            var duplicates = DuplicateRule.FindDuplicates(entries, new List<SkippedFile>());

            Assert.Empty(duplicates);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void CreateHashedGroups_GroupsMatchingContentsSeparatelyFromSameSizeFiles()
    {
        string directory = CreateTemporaryDirectory();

        try
        {
            string firstPath = Path.Combine(directory, "first.bin");
            string secondPath = Path.Combine(directory, "second.bin");
            string differentPath = Path.Combine(directory, "different.bin");
            string missingSingletonPath = Path.Combine(directory, "missing-singleton.bin");

            File.WriteAllBytes(firstPath, [1, 2, 3]);
            File.WriteAllBytes(secondPath, [1, 2, 3]);
            File.WriteAllBytes(differentPath, [4, 5, 6]);

            var timestamp = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var entries = new[]
            {
                CreateEntry(firstPath, timestamp),
                CreateEntry(secondPath, timestamp.AddDays(1)),
                CreateEntry(differentPath, timestamp.AddDays(-1)),
                new FileEntry(
                    missingSingletonPath,
                    Path.GetFileName(missingSingletonPath),
                    Path.GetExtension(missingSingletonPath),
                    1,
                    timestamp,
                    timestamp,
                    timestamp)
            };
            var buckets = DuplicateRule.CreateBuckets(entries);
            var skippedFiles = new List<SkippedFile>();

            var result = DuplicateRule.CreateHashedGroups(buckets, skippedFiles);

            var hashGroups = Assert.Single(result).Value.Values.ToList();
            Assert.Contains(hashGroups, group => group.Count == 2);
            Assert.Contains(hashGroups, group => group.Count == 1);
            Assert.Empty(skippedFiles);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void FindDuplicates_SkipsUnreadableFileAndContinuesHashing()
    {
        string directory = CreateTemporaryDirectory();

        try
        {
            string firstPath = Path.Combine(directory, "first.bin");
            string secondPath = Path.Combine(directory, "second.bin");
            string missingPath = Path.Combine(directory, "missing.bin");

            File.WriteAllBytes(firstPath, [1, 2, 3]);
            File.WriteAllBytes(secondPath, [1, 2, 3]);

            var timestamp = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var missingEntry = new FileEntry(
                missingPath,
                Path.GetFileName(missingPath),
                Path.GetExtension(missingPath),
                3,
                timestamp,
                timestamp,
                timestamp);
            var entries = new[]
            {
                CreateEntry(firstPath, timestamp),
                CreateEntry(secondPath, timestamp.AddDays(1)),
                missingEntry
            };
            var skippedFiles = new List<SkippedFile>();

            var duplicates = DuplicateRule.FindDuplicates(entries, skippedFiles);

            Assert.Single(skippedFiles);
            Assert.Equal(missingPath, skippedFiles[0].FilePath);
            Assert.Equal(nameof(IOException), skippedFiles[0].SkippedReason);
            Assert.Single(duplicates);
            Assert.Equal(secondPath, duplicates[0].File.Path);
            Assert.Contains(firstPath, duplicates[0].Reason.Text);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static FileEntry CreateEntry(string path, DateTime createdUtc)
    {
        return FileEntry.FromFileInfo(new FileInfo(path)) with
        {
            CreatedUtc = createdUtc
        };
    }

    private static string CreateTemporaryDirectory()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"Shred-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        return directory;
    }
}
