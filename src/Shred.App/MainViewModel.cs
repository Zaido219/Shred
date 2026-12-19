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
    private ScanResult? _lastScanResult;
    private string _lastScanSummary = string.Empty;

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

    public IReadOnlyList<Confidence> ConfidenceLevels { get; } = Enum.GetValues<Confidence>();

    [ObservableProperty]
    private SortKey _selectedSortKey = SortKey.Touch;

    [ObservableProperty]
    private bool _isDescending = true;

    [ObservableProperty]
    private string _topNText = string.Empty;

    [ObservableProperty]
    private bool _isSuggestMode;

    [ObservableProperty]
    private Confidence _selectedMinimumConfidence = Confidence.Medium;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ScanCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelCommand))]
    private bool _isScanning;

    [ObservableProperty]
    private string _statusText = string.Empty;

    private bool CanScan() => !IsScanning;

    private bool CanCancel() => IsScanning;

    partial void OnSelectedSortKeyChanged(SortKey value)
    {
        if (!IsSuggestMode)
            ApplySort();
    }

    partial void OnIsDescendingChanged(bool value)
    {
        if (!IsSuggestMode)
            ApplySort();
    }

    partial void OnTopNTextChanged(string value) => ApplySort();

    partial void OnIsSuggestModeChanged(bool value) => ApplySort();

    partial void OnSelectedMinimumConfidenceChanged(Confidence value)
    {
        if (IsSuggestMode)
            ApplySort();
    }

    [RelayCommand(CanExecute = nameof(CanScan))]
    private async Task Scan()
    {
        if (!TryBuildSortOptions(out _))
            return;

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
            var scanResult = await Task.Run(
                () => _shredService.Scan(
                    roots,
                    cancellationToken: cancellation.Token,
                    progress: progress),
                cancellation.Token);

            _lastScanResult = scanResult;
            _lastScanSummary = $"Scanned {scanResult.Entries.Count} files, skipped {scanResult.SkippedCount}";
            if (TryBuildSortOptions(out var sortOptions))
            {
                FillRows(sortOptions);
                StatusText = _lastScanSummary;
            }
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

    private void ApplySort()
    {
        if (_lastScanResult is null || IsScanning)
            return;

        if (!TryBuildSortOptions(out var sortOptions))
            return;

        FillRows(sortOptions);
        StatusText = _lastScanSummary;
    }

    private bool TryBuildSortOptions(out SortOptions sortOptions)
    {
        sortOptions = new SortOptions(SelectedSortKey, IsDescending, null);

        if (string.IsNullOrWhiteSpace(TopNText))
            return true;

        if (!int.TryParse(TopNText, out var top) || top <= 0)
        {
            StatusText = "Top must be a positive whole number.";
            return false;
        }

        sortOptions = sortOptions with { Top = top };
        return true;
    }

    private void FillRows(SortOptions sortOptions)
    {
        if (IsSuggestMode)
        {
            var suggestionOptions = new SuggestionOptions
            {
                minimumConfidence = SelectedMinimumConfidence
            };
            var suggestions = _shredService.Suggest(_lastScanResult!, suggestionOptions, sortOptions.Top);
            Rows.Clear();
            foreach (var suggestion in suggestions)
            {
                Rows.Add(new FileRowViewModel(suggestion.FileEntry));
            }
            return;
        }

        var fileList = _shredService.BuildFileList(_lastScanResult!.Entries, sortOptions);
        Rows.Clear();
        foreach (var file in fileList.DisplayedFiles)
        {
            Rows.Add(new FileRowViewModel(file));
        }
    }
}
