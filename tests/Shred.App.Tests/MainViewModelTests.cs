using Shred.Core.DeletionHandler;
using Shred.Core.Models;
using Shred.Core.Scanner;
using Shred.Core.Services;

namespace Shred.App.Tests;

public class MainViewModelTests
{
    [Fact]
    public void SuggestOptions_DefaultToCliDefaults()
    {
        var viewModel = new MainViewModel(new ShredService());

        Assert.False(viewModel.IsSuggestMode);
        Assert.Equal(Enum.GetValues<Confidence>(), viewModel.ConfidenceLevels);
        Assert.Equal(Confidence.Medium, viewModel.SelectedMinimumConfidence);
    }

    [Fact]
    public async Task SuggestMode_FiltersByMinimumConfidenceWithoutRescanning()
    {
        var established = DateTime.UtcNow.AddDays(-60);
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\low.exe", 101, established),
                CreateEntry(@"C:\scan\medium.tmp", 102, established),
                CreateEntry(@"C:\scan\high.tmp", 0, established)
            ]
        };
        var scanner = new FakeScanner(scanResult);
        var viewModel = new MainViewModel(new ShredService(scanner));

        await viewModel.ScanCommand.ExecuteAsync(null);
        Assert.Equal(3, viewModel.Rows.Count);
        var callsAfterScan = scanner.CallCount;

        viewModel.IsSuggestMode = true;
        Assert.Equal(
            new[] { "high.tmp", "medium.tmp" },
            viewModel.Rows.Select(row => row.Name));

        viewModel.SelectedMinimumConfidence = Confidence.Low;
        Assert.Equal(
            new[] { "high.tmp", "medium.tmp", "low.exe" },
            viewModel.Rows.Select(row => row.Name));

        viewModel.SelectedMinimumConfidence = Confidence.High;
        Assert.Equal(
            new[] { "high.tmp" },
            viewModel.Rows.Select(row => row.Name));

        viewModel.IsSuggestMode = false;
        Assert.Equal(3, viewModel.Rows.Count);
        Assert.Equal(callsAfterScan, scanner.CallCount);
    }

    [Fact]
    public async Task SuggestMode_ShowsEstablishedAndRecentSectionsWithConfidenceAndReasons()
    {
        var established = DateTime.UtcNow.AddDays(-60);
        var recent = DateTime.UtcNow.AddDays(-1);
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\recent.tmp", 103, recent),
                CreateEntry(@"C:\scan\established.tmp", 102, established)
            ]
        };
        var viewModel = new MainViewModel(new ShredService(new FakeScanner(scanResult)));

        await viewModel.ScanCommand.ExecuteAsync(null);
        viewModel.IsSuggestMode = true;

        Assert.Equal(
            new[] { "established.tmp", "recent.tmp" },
            viewModel.Rows.Select(row => row.Name));
        Assert.Equal(
            new[] { "Established", "Recent" },
            viewModel.Rows.Select(row => row.GroupName));
        Assert.Equal(
            new[] { Tier.Established, Tier.Recent },
            viewModel.Rows.Select(row => row.Tier!.Value));
        Assert.All(viewModel.Rows, row =>
        {
            Assert.Equal(Confidence.Medium, row.Confidence!.Value);
            Assert.Equal("Medium", row.DisplayConfidence);
            Assert.True(row.HasReasons);
            Assert.Contains("temporary", row.ReasonsText, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public async Task SuggestMode_ShowsHeaderSummaryAndEmptyMessage()
    {
        var established = DateTime.UtcNow.AddDays(-60);
        var recent = DateTime.UtcNow.AddDays(-1);
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\one.tmp", 1024, established),
                CreateEntry(@"C:\scan\two.tmp", 2048, established),
                CreateEntry(@"C:\scan\three.tmp", 3072, recent)
            ]
        };
        var viewModel = new MainViewModel(new ShredService(new FakeScanner(scanResult)));

        await viewModel.ScanCommand.ExecuteAsync(null);
        viewModel.IsSuggestMode = true;

        Assert.True(viewModel.ShowSuggestionHeader);
        Assert.False(viewModel.ShowNoSuggestionsMessage);
        Assert.Equal(
            "3 suggestions (2 established, 1 recent), ~6.00 KB reclaimable",
            viewModel.SuggestionHeaderText);

        viewModel.SelectedMinimumConfidence = Confidence.High;
        Assert.Empty(viewModel.Rows);
        Assert.False(viewModel.ShowSuggestionHeader);
        Assert.True(viewModel.ShowNoSuggestionsMessage);
        Assert.Equal("Nothing to suggest.", viewModel.NoSuggestionsMessage);
        Assert.Equal(string.Empty, viewModel.SuggestionHeaderText);

        viewModel.IsSuggestMode = false;
        Assert.False(viewModel.ShowSuggestionHeader);
        Assert.False(viewModel.ShowNoSuggestionsMessage);
        Assert.Equal(3, viewModel.Rows.Count);
    }

    [Fact]
    public async Task SuggestMode_OrdersEstablishedBeforeRecentThenByScore()
    {
        var established = DateTime.UtcNow.AddDays(-60);
        var recent = DateTime.UtcNow.AddDays(-1);
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\recent (1).tmp", 103, recent),
                CreateEntry(@"C:\scan\old.exe", 101, established),
                CreateEntry(@"C:\scan\old.tmp", 102, established),
                CreateEntry(@"C:\scan\old (1).tmp", 104, established)
            ]
        };
        var viewModel = new MainViewModel(new ShredService(new FakeScanner(scanResult)));

        await viewModel.ScanCommand.ExecuteAsync(null);
        viewModel.SelectedMinimumConfidence = Confidence.Low;
        viewModel.IsSuggestMode = true;

        Assert.Equal(
            new[]
            {
                "old (1).tmp",
                "old.tmp",
                "old.exe",
                "recent (1).tmp"
            },
            viewModel.Rows.Select(row => row.Name));
        Assert.Equal(
            new[] { "Established", "Established", "Established", "Recent" },
            viewModel.Rows.Select(row => row.GroupName));
        Assert.Equal(
            new[] { Confidence.High, Confidence.Medium, Confidence.Low, Confidence.High },
            viewModel.Rows.Select(row => row.Confidence!.Value));
    }

    [Fact]
    public async Task SuggestMode_SummaryCountsAndSizeMatchDisplayedSuggestions()
    {
        var established = DateTime.UtcNow.AddDays(-60);
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\one.tmp", 4096, established),
                CreateEntry(@"C:\scan\two (1).tmp", 8192, established),
                CreateEntry(@"C:\scan\three.exe", 100, established)
            ]
        };
        var viewModel = new MainViewModel(new ShredService(new FakeScanner(scanResult)));

        await viewModel.ScanCommand.ExecuteAsync(null);
        viewModel.IsSuggestMode = true;
        viewModel.TopNText = "1";

        Assert.Equal("1 suggestions (1 established, 0 recent), ~8.00 KB reclaimable", viewModel.SuggestionHeaderText);
        Assert.Equal(new[] { "two (1).tmp" }, viewModel.Rows.Select(row => row.Name));

        viewModel.TopNText = string.Empty;
        Assert.Equal("2 suggestions (2 established, 0 recent), ~12.00 KB reclaimable", viewModel.SuggestionHeaderText);
        Assert.Equal("8.00 KB", viewModel.Rows[0].DisplaySize);
    }

    [Fact]
    public async Task SelectingRows_UpdatesSelectedCountAndSizeText()
    {
        var timestamp = DateTime.UnixEpoch;
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\one\a.bin", 1024, timestamp),
                CreateEntry(@"C:\scan\two\b.bin", 2048, timestamp),
                CreateEntry(@"C:\scan\three\c.bin", 512, timestamp)
            ]
        };
        var viewModel = new MainViewModel(new ShredService(new FakeScanner(scanResult)));

        await viewModel.ScanCommand.ExecuteAsync(null);
        Assert.Equal(0, viewModel.SelectedCount);
        Assert.Equal("0 B", viewModel.SelectedSizeText);

        var rowA = viewModel.Rows.Single(row => row.Name == "a.bin");
        var rowB = viewModel.Rows.Single(row => row.Name == "b.bin");

        rowA.IsSelected = true;
        Assert.Equal(1, viewModel.SelectedCount);
        Assert.Equal("1.00 KB", viewModel.SelectedSizeText);

        rowB.IsSelected = true;
        Assert.Equal(2, viewModel.SelectedCount);
        Assert.Equal("3.00 KB", viewModel.SelectedSizeText);

        rowA.IsSelected = false;
        Assert.Equal(1, viewModel.SelectedCount);
        Assert.Equal("2.00 KB", viewModel.SelectedSizeText);
    }

    [Fact]
    public async Task MultipleSelections_SurviveReSortWhenRowPositionsChange()
    {
        var t1 = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\one\first.bin", 100, t1.AddDays(2)),
                CreateEntry(@"C:\scan\two\second.bin", 300, t1),
                CreateEntry(@"C:\scan\three\third.bin", 200, t1.AddDays(1))
            ]
        };
        var viewModel = new MainViewModel(new ShredService(new FakeScanner(scanResult)));
        await viewModel.ScanCommand.ExecuteAsync(null);

        Assert.Equal(
            new[] { "first.bin", "third.bin", "second.bin" },
            viewModel.Rows.Select(row => row.Name));
        var firstRow = viewModel.Rows.Single(row => row.Name == "first.bin");
        var thirdRow = viewModel.Rows.Single(row => row.Name == "third.bin");
        firstRow.IsSelected = true;
        thirdRow.IsSelected = true;

        viewModel.SelectedSortKey = SortKey.Size;
        Assert.Equal(
            new[] { "second.bin", "third.bin", "first.bin" },
            viewModel.Rows.Select(row => row.Name));
        Assert.True(viewModel.Rows.Single(row => row.Name == "first.bin").IsSelected);
        Assert.False(viewModel.Rows.Single(row => row.Name == "second.bin").IsSelected);
        Assert.True(viewModel.Rows.Single(row => row.Name == "third.bin").IsSelected);
        Assert.Equal(2, viewModel.SelectedCount);
        Assert.Equal("300 B", viewModel.SelectedSizeText);

        viewModel.IsDescending = false;
        Assert.Equal(
            new[] { "first.bin", "third.bin", "second.bin" },
            viewModel.Rows.Select(row => row.Name));
        Assert.True(viewModel.Rows.Single(row => row.Name == "first.bin").IsSelected);
        Assert.False(viewModel.Rows.Single(row => row.Name == "second.bin").IsSelected);
        Assert.True(viewModel.Rows.Single(row => row.Name == "third.bin").IsSelected);
        Assert.Equal(2, viewModel.SelectedCount);
        Assert.Equal("300 B", viewModel.SelectedSizeText);
    }

    [Fact]
    public async Task Selection_SurvivesReSortByFullPath()
    {
        var t1 = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\a\a.bin", 100, t1),
                CreateEntry(@"C:\scan\b\b.bin", 300, t1.AddDays(2)),
                CreateEntry(@"C:\scan\c\c.bin", 200, t1.AddDays(1))
            ]
        };
        var viewModel = new MainViewModel(new ShredService(new FakeScanner(scanResult)));
        await viewModel.ScanCommand.ExecuteAsync(null);

        var selectedRow = viewModel.Rows.Single(row => row.Name == "a.bin");
        selectedRow.IsSelected = true;
        var selectedPath = selectedRow.FullPath;

        viewModel.SelectedSortKey = SortKey.Size;

        var reSortedRow = viewModel.Rows.Single(row => row.FullPath == selectedPath);
        Assert.NotSame(selectedRow, reSortedRow);
        Assert.True(reSortedRow.IsSelected);
        Assert.Equal(1, viewModel.SelectedCount);
        Assert.Equal("100 B", viewModel.SelectedSizeText);

        viewModel.IsDescending = false;
        Assert.True(viewModel.Rows.Single(row => row.FullPath == selectedPath).IsSelected);
        Assert.Equal(1, viewModel.SelectedCount);

        viewModel.Rows.Single(row => row.FullPath == selectedPath).IsSelected = false;
        viewModel.SelectedSortKey = SortKey.Type;
        Assert.False(viewModel.Rows.Single(row => row.FullPath == selectedPath).IsSelected);
        Assert.Equal(0, viewModel.SelectedCount);
    }

    [Fact]
    public async Task SelectionCommands_SelectAllClearAndPerSection()
    {
        var established = DateTime.UtcNow.AddDays(-60);
        var recent = DateTime.UtcNow.AddDays(-1);
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\a.tmp", 1024, established),
                CreateEntry(@"C:\scan\b.tmp", 2048, established),
                CreateEntry(@"C:\scan\c.tmp", 3072, recent)
            ]
        };
        var viewModel = new MainViewModel(new ShredService(new FakeScanner(scanResult)));
        await viewModel.ScanCommand.ExecuteAsync(null);

        viewModel.SelectAllCommand.Execute(null);
        Assert.Equal(3, viewModel.SelectedCount);
        Assert.All(viewModel.Rows, row => Assert.True(row.IsSelected));
        Assert.Equal("6.00 KB", viewModel.SelectedSizeText);

        viewModel.ClearSelectionCommand.Execute(null);
        Assert.Equal(0, viewModel.SelectedCount);
        Assert.All(viewModel.Rows, row => Assert.False(row.IsSelected));
        Assert.Equal("0 B", viewModel.SelectedSizeText);

        viewModel.IsSuggestMode = true;
        viewModel.SelectSectionCommand.Execute(Tier.Established);
        Assert.Equal(2, viewModel.SelectedCount);
        Assert.All(
            viewModel.Rows.Where(row => row.Tier == Tier.Established),
            row => Assert.True(row.IsSelected));
        Assert.All(
            viewModel.Rows.Where(row => row.Tier == Tier.Recent),
            row => Assert.False(row.IsSelected));
        Assert.Equal("3.00 KB", viewModel.SelectedSizeText);

        viewModel.SelectSectionCommand.Execute("Recent");
        Assert.Equal(3, viewModel.SelectedCount);
        Assert.Equal("6.00 KB", viewModel.SelectedSizeText);

        viewModel.ClearSelectionCommand.Execute(null);
        Assert.Equal(0, viewModel.SelectedCount);
    }

    [Fact]
    public async Task DeleteCommand_IsEnabledOnlyWithSelectionAndShowsReviewList()
    {
        var timestamp = DateTime.UnixEpoch;
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\one\a.bin", 1024, timestamp),
                CreateEntry(@"C:\scan\two\b.bin", 2048, timestamp)
            ]
        };
        var dialog = new FakeDialogService { ConfirmResult = false };
        var viewModel = new MainViewModel(new ShredService(new FakeScanner(scanResult)), dialog);
        await viewModel.ScanCommand.ExecuteAsync(null);

        Assert.False(viewModel.DeleteCommand.CanExecute(null));

        var rowA = viewModel.Rows.Single(row => row.Name == "a.bin");
        var rowB = viewModel.Rows.Single(row => row.Name == "b.bin");
        rowA.IsSelected = true;
        Assert.True(viewModel.DeleteCommand.CanExecute(null));

        rowB.IsSelected = true;
        viewModel.DeleteCommand.Execute(null);

        var call = Assert.Single(dialog.ConfirmCalls);
        Assert.Equal("Confirm deletion", call.Title);
        Assert.Contains(@"C:\scan\one\a.bin", call.Message);
        Assert.Contains(@"C:\scan\two\b.bin", call.Message);
        Assert.Contains("Selected: 2 files, 3.00 KB", call.Message);
        Assert.Empty(dialog.Messages);

        rowA.IsSelected = false;
        rowB.IsSelected = false;
        Assert.False(viewModel.DeleteCommand.CanExecute(null));
    }

    [Fact]
    public async Task DeleteCommand_WhenConfirmed_CallsDeletionServiceForSelectedRows()
    {
        var timestamp = DateTime.UnixEpoch;
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\one\a.bin", 100, timestamp),
                CreateEntry(@"C:\scan\two\b.bin", 200, timestamp),
                CreateEntry(@"C:\scan\three\c.bin", 300, timestamp)
            ]
        };
        var dialog = new FakeDialogService { ConfirmResult = true };
        var deletionService = new FakeDeletionService();
        var viewModel = new MainViewModel(
            new ShredService(new FakeScanner(scanResult)),
            dialog,
            deletionService);
        await viewModel.ScanCommand.ExecuteAsync(null);

        viewModel.Rows.Single(row => row.Name == "a.bin").IsSelected = true;
        viewModel.Rows.Single(row => row.Name == "c.bin").IsSelected = true;
        viewModel.DeleteCommand.Execute(null);

        Assert.Single(dialog.ConfirmCalls);
        Assert.Equal(2, deletionService.CallCount);
        Assert.Equal(
            new[] { @"C:\scan\one\a.bin", @"C:\scan\three\c.bin" },
            deletionService.ReceivedFiles.Select(file => file.Path));
        Assert.DoesNotContain(@"C:\scan\two\b.bin", deletionService.ReceivedFiles.Select(file => file.Path));
    }

    [Fact]
    public async Task DeleteCommand_WhenCancelled_DoesNotCallDeletionService()
    {
        var timestamp = DateTime.UnixEpoch;
        var scanResult = new ScanResult
        {
            Entries = [CreateEntry(@"C:\scan\one\a.bin", 100, timestamp)]
        };
        var dialog = new FakeDialogService { ConfirmResult = false };
        var deletionService = new FakeDeletionService();
        var viewModel = new MainViewModel(
            new ShredService(new FakeScanner(scanResult)),
            dialog,
            deletionService);
        await viewModel.ScanCommand.ExecuteAsync(null);

        viewModel.Rows.Single().IsSelected = true;
        viewModel.DeleteCommand.Execute(null);

        Assert.Single(dialog.ConfirmCalls);
        Assert.Equal(0, deletionService.CallCount);
        Assert.Empty(deletionService.ReceivedFiles);
    }

    [Fact]
    public async Task DeleteCommand_RemovesDeletedRowsAndShowsResultWithoutRescanning()
    {
        var timestamp = DateTime.UnixEpoch;
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\one\a.bin", 100, timestamp),
                CreateEntry(@"C:\scan\two\b.bin", 200, timestamp),
                CreateEntry(@"C:\scan\three\c.bin", 300, timestamp)
            ]
        };
        var scanner = new FakeScanner(scanResult);
        var dialog = new FakeDialogService { ConfirmResult = true };
        var deletionService = new FakeDeletionService();
        var viewModel = new MainViewModel(
            new ShredService(scanner),
            dialog,
            deletionService);
        await viewModel.ScanCommand.ExecuteAsync(null);
        var callsAfterScan = scanner.CallCount;

        viewModel.Rows.Single(row => row.Name == "a.bin").IsSelected = true;
        viewModel.Rows.Single(row => row.Name == "c.bin").IsSelected = true;
        viewModel.DeleteCommand.Execute(null);

        Assert.Equal(new[] { "b.bin" }, viewModel.Rows.Select(row => row.Name));
        Assert.Equal(0, viewModel.SelectedCount);
        Assert.Equal(callsAfterScan, scanner.CallCount);
        Assert.Equal("Deleted 2, failed 0.", viewModel.StatusText);
        var message = Assert.Single(dialog.Messages);
        Assert.Equal("Deletion result", message.Title);
        Assert.Contains("Deleted 2, failed 0.", message.Message);

        viewModel.SelectedSortKey = SortKey.Size;
        Assert.Equal(new[] { "b.bin" }, viewModel.Rows.Select(row => row.Name));
        Assert.Equal(callsAfterScan, scanner.CallCount);
    }

    [Fact]
    public async Task DeleteCommand_WithPartialFailure_ContinuesAndReportsReasons()
    {
        var timestamp = DateTime.UnixEpoch;
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\one\a.bin", 100, timestamp),
                CreateEntry(@"C:\scan\two\b.bin", 200, timestamp),
                CreateEntry(@"C:\scan\three\c.bin", 300, timestamp)
            ]
        };
        var dialog = new FakeDialogService { ConfirmResult = true };
        var deletionService = new FakeDeletionService
        {
            OnDelete = file => file.Path.EndsWith("b.bin", StringComparison.Ordinal)
                ? new RecycleBinMoveResult(
                    file.Path,
                    RecycleBinMoveStatus.Failed,
                    null,
                    "Access denied.")
                : new RecycleBinMoveResult(
                    file.Path,
                    RecycleBinMoveStatus.MovedToRecycleBin,
                    DateTime.UtcNow)
        };
        var viewModel = new MainViewModel(
            new ShredService(new FakeScanner(scanResult)),
            dialog,
            deletionService);
        await viewModel.ScanCommand.ExecuteAsync(null);

        viewModel.SelectAllCommand.Execute(null);
        viewModel.DeleteCommand.Execute(null);

        Assert.Equal(3, deletionService.CallCount);
        var remainingRow = Assert.Single(viewModel.Rows);
        Assert.Equal("b.bin", remainingRow.Name);
        Assert.True(remainingRow.IsSelected);
        Assert.Equal(1, viewModel.SelectedCount);
        Assert.Equal("Deleted 2, failed 1.", viewModel.StatusText);
        var message = Assert.Single(dialog.Messages);
        Assert.Contains("Deleted 2, failed 1.", message.Message);
        Assert.Contains(@"C:\scan\two\b.bin", message.Message);
        Assert.Contains("Access denied.", message.Message);
    }

    [Fact]
    public async Task DeleteCommand_WhenDryRunConfirmed_NeverCallsDeletionService()
    {
        var timestamp = DateTime.UnixEpoch;
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\one\a.bin", 100, timestamp),
                CreateEntry(@"C:\scan\two\b.bin", 200, timestamp)
            ]
        };
        var dialog = new FakeDialogService { ConfirmResult = true };
        var deletionService = new FakeDeletionService();
        var viewModel = new MainViewModel(
            new ShredService(new FakeScanner(scanResult)),
            dialog,
            deletionService);
        await viewModel.ScanCommand.ExecuteAsync(null);

        viewModel.IsDryRun = true;
        viewModel.Rows.Single(row => row.Name == "a.bin").IsSelected = true;
        viewModel.DeleteCommand.Execute(null);

        Assert.Single(dialog.ConfirmCalls);
        Assert.Equal(0, deletionService.CallCount);
        Assert.Empty(deletionService.ReceivedFiles);
        Assert.Equal(2, viewModel.Rows.Count);
        var message = Assert.Single(dialog.Messages);
        Assert.Contains("[DRY RUN]", message.Message);
        Assert.Contains(@"C:\scan\one\a.bin", message.Message);
    }

    [Fact]
    public async Task DeleteCommand_WhenDryRunCancelled_DoesNotShowResultOrDelete()
    {
        var timestamp = DateTime.UnixEpoch;
        var scanResult = new ScanResult
        {
            Entries = [CreateEntry(@"C:\scan\one\a.bin", 100, timestamp)]
        };
        var dialog = new FakeDialogService { ConfirmResult = false };
        var deletionService = new FakeDeletionService();
        var viewModel = new MainViewModel(
            new ShredService(new FakeScanner(scanResult)),
            dialog,
            deletionService);
        await viewModel.ScanCommand.ExecuteAsync(null);

        viewModel.IsDryRun = true;
        viewModel.Rows.Single().IsSelected = true;
        viewModel.DeleteCommand.Execute(null);

        Assert.Single(dialog.ConfirmCalls);
        Assert.Equal(0, deletionService.CallCount);
        Assert.Empty(dialog.Messages);
    }

    [Fact]
    public async Task Scan_PopulatesSkippedFilesPanel()
    {
        var timestamp = DateTime.UnixEpoch;
        var scanResult = new ScanResult
        {
            Entries = [CreateEntry(@"C:\scan\one\report.pdf", 2048, timestamp)],
            SkippedFiles =
            [
                new SkippedFile
                {
                    FilePath = @"C:\scan\blocked.txt",
                    SkippedReason = "UnauthorizedAccessException"
                },
                new SkippedFile
                {
                    FilePath = @"C:\scan\locked.txt",
                    SkippedReason = "IOException"
                }
            ]
        };
        var viewModel = new MainViewModel(new ShredService(new FakeScanner(scanResult)));

        Assert.False(viewModel.ShowSkippedFiles);
        Assert.Equal(0, viewModel.SkippedCount);
        Assert.False(viewModel.ShowSkippedPanel);

        await viewModel.ScanCommand.ExecuteAsync(null);

        Assert.Equal(2, viewModel.SkippedCount);
        Assert.Equal(
            new[] { @"C:\scan\blocked.txt", @"C:\scan\locked.txt" },
            viewModel.SkippedFiles.Select(file => file.FilePath));
        Assert.Equal(
            new[] { "UnauthorizedAccessException", "IOException" },
            viewModel.SkippedFiles.Select(file => file.Reason));
        Assert.False(viewModel.ShowSkippedPanel);

        viewModel.ShowSkippedFiles = true;
        Assert.True(viewModel.ShowSkippedPanel);

        viewModel.ShowSkippedFiles = false;
        Assert.False(viewModel.ShowSkippedPanel);
    }

    [Fact]
    public async Task Scan_WithNoSkippedFiles_KeepsSkippedPanelHidden()
    {
        var scanResult = new ScanResult
        {
            Entries = [CreateEntry(@"C:\scan\one\report.pdf", 2048, DateTime.UnixEpoch)]
        };
        var viewModel = new MainViewModel(new ShredService(new FakeScanner(scanResult)));

        await viewModel.ScanCommand.ExecuteAsync(null);
        viewModel.ShowSkippedFiles = true;

        Assert.Equal(0, viewModel.SkippedCount);
        Assert.Empty(viewModel.SkippedFiles);
        Assert.False(viewModel.ShowSkippedPanel);
    }

    [Fact]
    public void SortAndTopOptions_DefaultToCliDefaults()
    {
        var viewModel = new MainViewModel(new ShredService());

        Assert.Equal(Enum.GetValues<SortKey>(), viewModel.SortKeys);
        Assert.Equal(SortKey.Touch, viewModel.SelectedSortKey);
        Assert.True(viewModel.IsDescending);
        Assert.Equal(string.Empty, viewModel.TopNText);
        Assert.False(viewModel.IsDryRun);
    }

    [Fact]
    public async Task ChangingSortOptions_ReAppliesToLastScanResultWithoutRescanning()
    {
        var t1 = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var t2 = t1.AddDays(1);
        var t3 = t1.AddDays(2);
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\a\a.bin", 100, t3),
                CreateEntry(@"C:\scan\b\b.bin", 200, t2),
                CreateEntry(@"C:\scan\c\c.bin", 300, t1)
            ]
        };
        var scanner = new FakeScanner(scanResult);
        var viewModel = new MainViewModel(new ShredService(scanner));

        await viewModel.ScanCommand.ExecuteAsync(null);
        Assert.Equal(new[] { "a.bin", "b.bin", "c.bin" }, viewModel.Rows.Select(row => row.Name));
        var callsAfterScan = scanner.CallCount;

        viewModel.SelectedSortKey = SortKey.Size;
        Assert.Equal(new[] { "c.bin", "b.bin", "a.bin" }, viewModel.Rows.Select(row => row.Name));
        Assert.Equal(callsAfterScan, scanner.CallCount);

        viewModel.IsDescending = false;
        Assert.Equal(new[] { "a.bin", "b.bin", "c.bin" }, viewModel.Rows.Select(row => row.Name));

        viewModel.TopNText = "2";
        Assert.Equal(new[] { "a.bin", "b.bin" }, viewModel.Rows.Select(row => row.Name));
        Assert.Equal(callsAfterScan, scanner.CallCount);
    }

    [Fact]
    public async Task ChangingSortKeyAndDirection_ReAppliesEverySortKey()
    {
        var jan1 = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntryWithDates(@"C:\scan\one\alpha.bin", 100, jan1, jan1.AddDays(3)),
                CreateEntryWithDates(@"C:\scan\one\beta.txt", 300, jan1.AddDays(2), jan1),
                CreateEntryWithDates(@"C:\scan\one\gamma.pdf", 200, jan1.AddDays(1), jan1.AddDays(1)),
                CreateEntryWithDates(@"C:\scan\one\delta.txt", 400, jan1.AddDays(3), jan1)
            ]
        };
        var scanner = new FakeScanner(scanResult);
        var viewModel = new MainViewModel(new ShredService(scanner));

        await viewModel.ScanCommand.ExecuteAsync(null);
        Assert.Equal(
            new[] { "alpha.bin", "delta.txt", "beta.txt", "gamma.pdf" },
            viewModel.Rows.Select(row => row.Name));
        var callsAfterScan = scanner.CallCount;

        viewModel.SelectedSortKey = SortKey.Created;
        Assert.Equal(
            new[] { "delta.txt", "beta.txt", "gamma.pdf", "alpha.bin" },
            viewModel.Rows.Select(row => row.Name));

        viewModel.IsDescending = false;
        Assert.Equal(
            new[] { "alpha.bin", "gamma.pdf", "beta.txt", "delta.txt" },
            viewModel.Rows.Select(row => row.Name));

        viewModel.SelectedSortKey = SortKey.Type;
        Assert.Equal(
            new[] { "alpha.bin", "gamma.pdf", "beta.txt", "delta.txt" },
            viewModel.Rows.Select(row => row.Name));

        viewModel.IsDescending = true;
        Assert.Equal(
            new[] { "delta.txt", "beta.txt", "gamma.pdf", "alpha.bin" },
            viewModel.Rows.Select(row => row.Name));

        viewModel.SelectedSortKey = SortKey.Size;
        Assert.Equal(
            new[] { "delta.txt", "beta.txt", "gamma.pdf", "alpha.bin" },
            viewModel.Rows.Select(row => row.Name));
        Assert.Equal(callsAfterScan, scanner.CallCount);
    }

    [Fact]
    public async Task TopNAppliesBeforeGroupingAndLimitsRowsOverall()
    {
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\one\large.bin", 100, DateTime.UnixEpoch),
                CreateEntry(@"C:\scan\one\small.bin", 10, DateTime.UnixEpoch),
                CreateEntry(@"C:\scan\two\medium.bin", 50, DateTime.UnixEpoch)
            ]
        };
        var viewModel = new MainViewModel(new ShredService(new FakeScanner(scanResult)));
        await viewModel.ScanCommand.ExecuteAsync(null);

        viewModel.SelectedSortKey = SortKey.Size;
        viewModel.TopNText = "2";

        Assert.Equal(
            new[] { "large.bin", "medium.bin" },
            viewModel.Rows.Select(row => row.Name));
        Assert.Equal(
            new[] { @"C:\scan\one", @"C:\scan\two" },
            viewModel.Rows.Select(row => row.Folder));
    }

    [Fact]
    public async Task Scan_WithOptionsSelectedBeforeScanning_AppliesThemToInitialRows()
    {
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\a\a.bin", 300, DateTime.UnixEpoch),
                CreateEntry(@"C:\scan\b\b.bin", 100, DateTime.UnixEpoch),
                CreateEntry(@"C:\scan\c\c.bin", 200, DateTime.UnixEpoch)
            ]
        };
        var viewModel = new MainViewModel(new ShredService(new FakeScanner(scanResult)));
        viewModel.SelectedSortKey = SortKey.Size;
        viewModel.IsDescending = false;
        viewModel.TopNText = "2";

        await viewModel.ScanCommand.ExecuteAsync(null);

        Assert.Equal(
            new[] { "b.bin", "c.bin" },
            viewModel.Rows.Select(row => row.Name));
        Assert.Equal("Scanned 3 files, skipped 0", viewModel.StatusText);
    }

    [Fact]
    public async Task InvalidTopN_ShowsMessageAndKeepsRows()
    {
        var scanResult = new ScanResult
        {
            Entries =
            [
                CreateEntry(@"C:\scan\a\a.bin", 100, DateTime.UnixEpoch),
                CreateEntry(@"C:\scan\b\b.bin", 200, DateTime.UnixEpoch),
                CreateEntry(@"C:\scan\c\c.bin", 300, DateTime.UnixEpoch)
            ]
        };
        var scanner = new FakeScanner(scanResult);
        var viewModel = new MainViewModel(new ShredService(scanner));
        await viewModel.ScanCommand.ExecuteAsync(null);
        var rowsBefore = viewModel.Rows.Select(row => row.Name).ToList();

        viewModel.TopNText = "abc";
        Assert.Equal("Top must be a positive whole number.", viewModel.StatusText);
        Assert.Equal(rowsBefore, viewModel.Rows.Select(row => row.Name));

        viewModel.TopNText = "0";
        Assert.Equal("Top must be a positive whole number.", viewModel.StatusText);
        Assert.Equal(rowsBefore, viewModel.Rows.Select(row => row.Name));

        viewModel.TopNText = "2";
        Assert.Equal("Scanned 3 files, skipped 0", viewModel.StatusText);
        Assert.Equal(2, viewModel.Rows.Count);
    }

    [Fact]
    public async Task InvalidTopN_BeforeScan_ShowsMessageAndDoesNotScan()
    {
        var scanner = new FakeScanner(new ScanResult());
        var viewModel = new MainViewModel(new ShredService(scanner));
        viewModel.TopNText = "-5";

        await viewModel.ScanCommand.ExecuteAsync(null);

        Assert.Equal("Top must be a positive whole number.", viewModel.StatusText);
        Assert.Equal(0, scanner.CallCount);
        Assert.Empty(viewModel.Rows);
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

    private static FileEntry CreateEntryWithDates(
        string path,
        long sizeBytes,
        DateTime createdUtc,
        DateTime touchedUtc) => new(
        path,
        Path.GetFileName(path),
        Path.GetExtension(path),
        sizeBytes,
        createdUtc,
        touchedUtc,
        touchedUtc);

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
