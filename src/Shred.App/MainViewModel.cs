using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Shred.Core.Models;
using Shred.Core.Services;

namespace Shred.App;

public partial class MainViewModel : ObservableObject
{
    private readonly ShredService _shredService;
    private CancellationTokenSource? _scanCancellation;

    public MainViewModel() : this(new ShredService())
    {
    }

    public MainViewModel(ShredService shredService)
    {
        ArgumentNullException.ThrowIfNull(shredService);
        _shredService = shredService;
    }

    public ObservableCollection<FileRowViewModel> Rows { get; } = [];

    public IReadOnlyList<SortKey> SortKeys { get; } = Enum.GetValues<SortKey>();

    [ObservableProperty]
    private SortKey _selectedSortKey = SortKey.Touch;

    [ObservableProperty]
    private bool _isDescending = true;

    [ObservableProperty]
    private string _topNText = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ScanCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelCommand))]
    private bool _isScanning;

    [ObservableProperty]
    private string _statusText = string.Empty;

    private bool CanScan() => !IsScanning;

    private bool CanCancel() => IsScanning;

    [RelayCommand(CanExecute = nameof(CanScan))]
    private async Task Scan()
    {
        IsScanning = true;
        StatusText = "Scanning...";
        using var cancellation = new CancellationTokenSource();
        _scanCancellation = cancellation;

        try
        {
            var progress = new Progress<ScanProgress>(p =>
            {
                if (IsScanning)
                    StatusText = $"Scanning... {p.ScannedFiles} files, skipped {p.SkippedFiles}";
            });
            var roots = KnownFolders.GetDefaultRoots();
            var (scanResult, fileList) = await Task.Run(() =>
            {
                var result = _shredService.Scan(
                    roots,
                    cancellationToken: cancellation.Token,
                    progress: progress);
                var sortOptions = new SortOptions(SortKey.Touch, Descending: true, Top: null);
                return (result, _shredService.BuildFileList(result.Entries, sortOptions));
            }, cancellation.Token);

            Rows.Clear();
            foreach (var file in fileList.DisplayedFiles)
            {
                Rows.Add(new FileRowViewModel(file));
            }

            StatusText = $"Scanned {scanResult.Entries.Count} files, skipped {scanResult.SkippedCount}";
        }
        catch (OperationCanceledException)
        {
            StatusText = "Scan cancelled.";
        }
        finally
        {
            _scanCancellation = null;
            IsScanning = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanCancel))]
    private void Cancel()
    {
        _scanCancellation?.Cancel();
    }
}
