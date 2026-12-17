using Shred.Core.Models;
using Shred.Core.Scanner;
using Shred.Core.Services;

namespace Shred.Core.Tests;

public class ShredServiceTests
{
    [Fact]
    public void Scan_AggregatesEntriesAndSkippedFilesAcrossRoots()
    {
        var scanner = new FakeScanner(new Dictionary<string, ScanResult>
        {
            [@"C:\one"] = new ScanResult
            {
                Entries = [CreateEntry(@"C:\one\a.txt", sizeBytes: 1)],
                SkippedFiles =
                [
                    new SkippedFile { FilePath = @"C:\one\blocked.txt", SkippedReason = "UnauthorizedAccessException" }
                ]
            },
            [@"C:\two"] = new ScanResult
            {
                Entries = [CreateEntry(@"C:\two\b.txt", sizeBytes: 2)],
                SkippedFiles =
                [
                    new SkippedFile { FilePath = @"C:\two\long.txt", SkippedReason = "PathTooLongException" }
                ]
            }
        });
        var service = new ShredService(scanner);
        var options = new ScanOptions { IncludeHidden = true };

        var result = service.Scan([@"C:\one", @"C:\two"], options);

        Assert.Equal(new[] { @"C:\one\a.txt", @"C:\two\b.txt" }, result.Entries.Select(e => e.Path));
        Assert.Equal(new[] { @"C:\one\blocked.txt", @"C:\two\long.txt" }, result.SkippedFiles.Select(s => s.FilePath));
        Assert.Equal(2, result.SkippedCount);
        Assert.Equal(new[] { @"C:\one", @"C:\two" }, scanner.VisitedRoots);
        Assert.All(scanner.ReceivedOptions, received => Assert.Same(options, received));
    }

    [Fact]
    public void BuildFileList_AppliesSortAndTopBeforeGrouping()
    {
        var root = Path.Combine("root");
        var firstFolder = Path.Combine(root, "first");
        var secondFolder = Path.Combine(root, "second");
        var largest = CreateEntry(Path.Combine(firstFolder, "largest.bin"), sizeBytes: 100);
        var middle = CreateEntry(Path.Combine(secondFolder, "middle.bin"), sizeBytes: 75);
        var smallest = CreateEntry(Path.Combine(firstFolder, "smallest.bin"), sizeBytes: 50);
        var service = new ShredService();
        var sortOptions = new SortOptions(SortKey.Size, Descending: true, Top: 2);

        var result = service.BuildFileList([largest, middle, smallest], sortOptions);

        Assert.Equal(new[] { largest, middle }, result.DisplayedFiles);
        Assert.Equal(new[] { firstFolder, secondFolder }, result.Folders.Select(group => group.Key));
        Assert.Equal(new[] { largest }, result.Folders[0]);
        Assert.Equal(new[] { middle }, result.Folders[1]);
    }

    [Fact]
    public void Suggest_AppliesConfidenceFilterAndTop()
    {
        var now = DateTime.UtcNow;
        var entries = new[]
        {
            CreateEntry(@"C:\temp\one.tmp", sizeBytes: 1, timestamp: now),
            CreateEntry(@"C:\temp\two.tmp", sizeBytes: 2, timestamp: now),
            CreateEntry(@"C:\temp\three.tmp", sizeBytes: 3, timestamp: now)
        };
        var scanResult = new ScanResult { Entries = [.. entries] };
        var service = new ShredService();

        var mediumTopTwo = service.Suggest(
            scanResult,
            new SuggestionOptions { minimumConfidence = Confidence.Medium },
            top: 2);
        var highOnly = service.Suggest(
            scanResult,
            new SuggestionOptions { minimumConfidence = Confidence.High });

        Assert.Equal(2, mediumTopTwo.Count);
        Assert.All(mediumTopTwo, suggestion => Assert.Equal(Confidence.Medium, suggestion.confidence));
        Assert.Empty(highOnly);
    }

    [Fact]
    public void Scan_ForwardsProgressWithCumulativeCountsAcrossRoots()
    {
        var scanner = new FakeScanner(new Dictionary<string, ScanResult>
        {
            [@"C:\one"] = new ScanResult
            {
                Entries = [CreateEntry(@"C:\one\a.txt")],
                SkippedFiles = [new SkippedFile { FilePath = @"C:\one\blocked.txt", SkippedReason = "UnauthorizedAccessException" }]
            },
            [@"C:\two"] = new ScanResult
            {
                Entries = [CreateEntry(@"C:\two\b.txt")],
                SkippedFiles = [new SkippedFile { FilePath = @"C:\two\blocked.txt", SkippedReason = "UnauthorizedAccessException" }]
            }
        });
        var reports = new List<ScanProgress>();
        var progress = new SynchronousProgress<ScanProgress>(reports.Add);
        var service = new ShredService(scanner);

        service.Scan([@"C:\one", @"C:\two"], progress: progress);

        Assert.Equal(new ScanProgress(1, 1), reports[0]);
        Assert.Equal(new ScanProgress(2, 2), reports[^1]);
        Assert.All(reports, report => Assert.True(report.ScannedFiles <= 2 && report.SkippedFiles <= 2));
    }

    [Fact]
    public void Scan_WhenCancelled_ThrowsOperationCanceled()
    {
        var service = new ShredService(new FakeScanner(new Dictionary<string, ScanResult>()));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(
            () => service.Scan([@"C:\one"], cancellationToken: cancellation.Token));
    }

    private static FileEntry CreateEntry(string path, long sizeBytes = 0, DateTime? timestamp = null)
    {
        var time = timestamp ?? DateTime.UnixEpoch;
        return new FileEntry(
            path,
            Path.GetFileName(path),
            Path.GetExtension(path),
            sizeBytes,
            time,
            time,
            time);
    }

    private sealed class SynchronousProgress<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }

    private sealed class FakeScanner : IFileScanner
    {
        private readonly Dictionary<string, ScanResult> _resultsByRoot;

        public List<string> VisitedRoots { get; } = [];
        public List<ScanOptions> ReceivedOptions { get; } = [];

        public FakeScanner(Dictionary<string, ScanResult> resultsByRoot)
        {
            _resultsByRoot = resultsByRoot;
        }

        public ScanResult Scan(
            string directoryPath,
            ScanOptions scanOptions,
            CancellationToken cancellationToken = default,
            IProgress<ScanProgress>? progress = null)
        {
            VisitedRoots.Add(directoryPath);
            ReceivedOptions.Add(scanOptions);
            var result = _resultsByRoot.TryGetValue(directoryPath, out var scanResult)
                ? scanResult
                : new ScanResult();
            progress?.Report(new ScanProgress(result.Entries.Count, result.SkippedFiles.Count));
            return result;
        }
    }
}
