using Shred.Core.Models;
using Shred.Core.Scanner;
using Shred.Core.Services;

namespace Shred.App.Tests;

public class MainViewModelTests
{
    [Fact]
    public void SortAndTopOptions_DefaultToCliDefaults()
    {
        var viewModel = new MainViewModel(new ShredService());

        Assert.Equal(Enum.GetValues<SortKey>(), viewModel.SortKeys);
        Assert.Equal(SortKey.Touch, viewModel.SelectedSortKey);
        Assert.True(viewModel.IsDescending);
        Assert.Equal(string.Empty, viewModel.TopNText);
    }

    [Fact]
    public async Task ScanCommand_FillsRowsAndStatusFromScannedEntries()
    {
        var timestamp = new DateTime(2026, 12, 17, 10, 30, 0, DateTimeKind.Utc);
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\one\report.pdf", 2048, timestamp),
                CreateEntry(@"C:\scan\two\notes.txt", 512, timestamp)
            ],
            SkippedFiles =
            [
                new SkippedFile { FilePath = @"C:\scan\blocked.txt", SkippedReason = "UnauthorizedAccessException" }
            ]
        };
        var scanner = new FakeScanner(scanResult);
        var viewModel = new MainViewModel(new ShredService(scanner));

        await viewModel.ScanCommand.ExecuteAsync(null);

        Assert.Equal("Scanned 2 files, skipped 1", viewModel.StatusText);
        Assert.Equal(2, viewModel.Rows.Count);
        Assert.Contains(viewModel.Rows, row => row.Name == "report.pdf" && row.Folder == @"C:\scan\one" && row.DisplaySize == "2.00 KB" && row.DisplayDate == "2026-12-17");
        Assert.Contains(viewModel.Rows, row => row.Name == "notes.txt" && row.Folder == @"C:\scan\two" && row.DisplaySize == "512 B" && row.DisplayDate == "2026-12-17");
    }

    [Fact]
    public async Task ScanCommand_SetsIsScanningAndStatusWhileRunning()
    {
        var scanResult = new ScanResult
        {
            Entries = [CreateEntry(@"C:\scan\one\report.pdf", 2048, DateTime.UnixEpoch)]
        };
        var scanner = new BlockingScanner(scanResult);
        var viewModel = new MainViewModel(new ShredService(scanner));

        Task scanTask = viewModel.ScanCommand.ExecuteAsync(null);
        Assert.True(scanner.WaitUntilStarted(TimeSpan.FromSeconds(5)));

        Assert.True(viewModel.IsScanning);
        Assert.Equal("Scanning...", viewModel.StatusText);
        Assert.False(viewModel.ScanCommand.CanExecute(null));
        Assert.True(viewModel.CancelCommand.CanExecute(null));

        scanner.Release();
        await scanTask;

        Assert.False(viewModel.IsScanning);
        Assert.Equal("Scanned 1 files, skipped 0", viewModel.StatusText);
        Assert.True(viewModel.ScanCommand.CanExecute(null));
        Assert.False(viewModel.CancelCommand.CanExecute(null));
        Assert.Single(viewModel.Rows);
    }

    [Fact]
    public async Task CancelCommand_CancelsScanAndLeavesExistingRowsUntouched()
    {
        var scanResult = new ScanResult
        {
            Entries = [CreateEntry(@"C:\scan\one\report.pdf", 2048, DateTime.UnixEpoch)]
        };
        var scanner = new BlockingScanner(scanResult);
        var viewModel = new MainViewModel(new ShredService(scanner));
        var existingRow = new FileRowViewModel(
            CreateEntry(@"C:\scan\previous\existing.txt", 100, DateTime.UnixEpoch));
        viewModel.Rows.Add(existingRow);
        Assert.False(viewModel.IsScanning);
        Assert.True(viewModel.ScanCommand.CanExecute(null));

        Task scanTask = viewModel.ScanCommand.ExecuteAsync(null);
        Assert.True(scanner.WaitUntilStarted(TimeSpan.FromSeconds(5)));
        Assert.True(viewModel.IsScanning);
        Assert.True(viewModel.CancelCommand.CanExecute(null));

        viewModel.CancelCommand.Execute(null);
        await scanTask;

        Assert.False(viewModel.IsScanning);
        Assert.Equal("Scan cancelled.", viewModel.StatusText);
        Assert.Same(existingRow, Assert.Single(viewModel.Rows));
        Assert.True(viewModel.ScanCommand.CanExecute(null));
        Assert.False(viewModel.CancelCommand.CanExecute(null));
    }

    private static FileEntry CreateEntry(string path, long sizeBytes, DateTime timestamp) => new(
        path,
        Path.GetFileName(path),
        Path.GetExtension(path),
        sizeBytes,
        timestamp,
        timestamp,
        timestamp);

    private sealed class FakeScanner : IFileScanner
    {
        private readonly ScanResult _result;
        public int CallCount { get; private set; }

        public FakeScanner(ScanResult result)
        {
            _result = result;
        }

        public ScanResult Scan(
            string directoryPath,
            ScanOptions scanOptions,
            CancellationToken cancellationToken = default,
            IProgress<ScanProgress>? progress = null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CallCount++;
            return CallCount == 1 ? _result : new ScanResult();
        }
    }

    private sealed class BlockingScanner : IFileScanner
    {
        private readonly ScanResult _result;
        private readonly ManualResetEventSlim _started = new(false);
        private readonly ManualResetEventSlim _release = new(false);
        private int _callCount;

        public BlockingScanner(ScanResult result)
        {
            _result = result;
        }

        public bool WaitUntilStarted(TimeSpan timeout) => _started.Wait(timeout);

        public void Release() => _release.Set();

        public ScanResult Scan(
            string directoryPath,
            ScanOptions scanOptions,
            CancellationToken cancellationToken = default,
            IProgress<ScanProgress>? progress = null)
        {
            if (Interlocked.Increment(ref _callCount) == 1)
            {
                _started.Set();
                _release.Wait(cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                return _result;
            }

            return new ScanResult();
        }
    }
}
