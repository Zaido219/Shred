using Shred.Core.Models;
using Shred.Core.Scanner;
using Shred.Core.Services;

namespace Shred.App.Tests;

public class MainViewModelTests
{
    [Fact]
    public async Task ScanCommand_FillsRowsFromScannedEntries()
    {
        var timestamp = new DateTime(2026, 12, 17, 10, 30, 0, DateTimeKind.Utc);
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\one\report.pdf", 2048, timestamp),
                CreateEntry(@"C:\scan\two\notes.txt", 512, timestamp)
            ]
        };
        var scanner = new FakeScanner(scanResult);
        var viewModel = new MainViewModel(new ShredService(scanner));

        await viewModel.ScanCommand.ExecuteAsync(null);

        Assert.Equal(2, viewModel.Rows.Count);
        Assert.Contains(viewModel.Rows, row => row.Name == "report.pdf" && row.Folder == @"C:\scan\one" && row.DisplaySize == "2.00 KB" && row.DisplayDate == "2026-12-17");
        Assert.Contains(viewModel.Rows, row => row.Name == "notes.txt" && row.Folder == @"C:\scan\two" && row.DisplaySize == "512 B" && row.DisplayDate == "2026-12-17");
    }

    [Fact]
    public async Task ScanCommand_SetsIsScanningAndDisablesCommandWhileRunning()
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
        Assert.False(viewModel.ScanCommand.CanExecute(null));

        scanner.Release();
        await scanTask;

        Assert.False(viewModel.IsScanning);
        Assert.True(viewModel.ScanCommand.CanExecute(null));
        Assert.Single(viewModel.Rows);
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

        public ScanResult Scan(string directoryPath, ScanOptions scanOptions)
        {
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

        public ScanResult Scan(string directoryPath, ScanOptions scanOptions)
        {
            if (Interlocked.Increment(ref _callCount) == 1)
            {
                _started.Set();
                _release.Wait();
                return _result;
            }

            return new ScanResult();
        }
    }
}
