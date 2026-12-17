using Shred.Core.Models;
using Shred.Core.Scanner;
using Shred.Core.Services;

namespace Shred.App.Tests;

public class MainViewModelTests
{
    [Fact]
    public void ScanCommand_FillsRowsFromScannedEntries()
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

        viewModel.ScanCommand.Execute(null);

        Assert.Equal(2, viewModel.Rows.Count);
        Assert.Contains(viewModel.Rows, row => row.Name == "report.pdf" && row.Folder == @"C:\scan\one" && row.DisplaySize == "2.00 KB" && row.DisplayDate == "2026-12-17");
        Assert.Contains(viewModel.Rows, row => row.Name == "notes.txt" && row.Folder == @"C:\scan\two" && row.DisplaySize == "512 B" && row.DisplayDate == "2026-12-17");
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
}
