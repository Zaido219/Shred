using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Shred.Core.DeletionHandler;
using Shred.Core.Models;
using Shred.Core.Services;
using CultureInfo = System.Globalization.CultureInfo;

namespace Shred.App;

public partial class MainViewModel : ObservableObject
{
    private readonly ShredService _shredService;
    private readonly IDialogService _dialogService;
    private readonly IDeletionService _deletionService;
    private readonly HashSet<string> _selectedPaths = new(StringComparer.OrdinalIgnoreCase);
    private bool _suppressSelectionUpdates;
    private CancellationTokenSource? _scanCancellation;
    private ScanResult? _lastScanResult;
    private string _lastScanSummary = string.Empty;

    public MainViewModel() : this(new ShredService())
    {
    }

    public MainViewModel(IDialogService dialogService, IDeletionService? deletionService = null)
        : this(
            new ShredService(),
            dialogService ?? throw new ArgumentNullException(nameof(dialogService)),
            deletionService)
    {
    }

    public MainViewModel(
        ShredService shredService,
        IDialogService? dialogService = null,
        IDeletionService? deletionService = null)
    {
        ArgumentNullException.ThrowIfNull(shredService);
        _shredService = shredService;
        _dialogService = dialogService ?? NullDialogService.Instance;
        _deletionService = deletionService ?? new DeletionService();
    }

    public ObservableCollection<FileRowViewModel> Rows { get; } = [];

    public ObservableCollection<SkippedFileViewModel> SkippedFiles { get; } = [];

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
    private bool _isDryRun;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSkippedPanel))]
    private bool _showSkippedFiles;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSkippedPanel))]
    private int _skippedCount;

    public bool ShowSkippedPanel => ShowSkippedFiles && SkippedCount > 0;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ScanCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelCommand))]
    private bool _isScanning;

    [ObservableProperty]
    private string _statusText = string.Empty;

    [ObservableProperty]
    private string _suggestionHeaderText = string.Empty;

    [ObservableProperty]
    private bool _showSuggestionHeader;

    [ObservableProperty]
    private bool _showNoSuggestionsMessage;

    public string NoSuggestionsMessage { get; } = "Nothing to suggest.";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    private int _selectedCount;

    [ObservableProperty]
    private string _selectedSizeText = "0 B";

    private bool CanScan() => !IsScanning;

    private bool CanCancel() => IsScanning;

    private bool CanDelete() => SelectedCount > 0;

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
            ReplaceSkippedFiles(scanResult.SkippedFiles);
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

    [RelayCommand]
    private void SelectAll()
    {
        SetRowsSelected(Rows, true);
    }

    [RelayCommand]
    private void ClearSelection()
    {
        _suppressSelectionUpdates = true;
        try
        {
            foreach (var row in Rows)
            {
                row.IsSelected = false;
            }

            _selectedPaths.Clear();
        }
        finally
        {
            _suppressSelectionUpdates = false;
        }

        UpdateSelectionSummary();
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private void Delete()
    {
        var selectedRows = Rows.Where(row => row.IsSelected).ToList();
        if (selectedRows.Count == 0)
            return;

        string reviewList = string.Join(
            Environment.NewLine,
            selectedRows.Select(row => $"{row.DisplaySize}  {row.FullPath}"));
        string message =
            $"Review the files selected for deletion:{Environment.NewLine}{Environment.NewLine}" +
            $"{reviewList}{Environment.NewLine}{Environment.NewLine}" +
            $"Selected: {selectedRows.Count} files, {SelectedSizeText}{Environment.NewLine}{Environment.NewLine}" +
            "Send these files to the Recycle Bin?";

        if (!_dialogService.Confirm("Confirm deletion", message))
            return;

        if (IsDryRun)
        {
            _dialogService.ShowMessage(
                "Dry run",
                $"[DRY RUN] Would move {selectedRows.Count} files to the Recycle Bin:" +
                $"{Environment.NewLine}{reviewList}");
            return;
        }

        var deletedRows = new List<FileRowViewModel>();
        var failures = new List<(FileRowViewModel Row, RecycleBinMoveResult Result)>();
        foreach (var row in selectedRows)
        {
            RecycleBinMoveResult result;
            try
            {
                result = _deletionService.SoftDelete(row.FileEntry);
            }
            catch (Exception ex)
            {
                result = new RecycleBinMoveResult(
                    row.FullPath,
                    RecycleBinMoveStatus.Failed,
                    null,
                    ex.Message);
            }

            if (result.Status == RecycleBinMoveStatus.MovedToRecycleBin)
            {
                deletedRows.Add(row);
            }
            else
            {
                failures.Add((row, result));
            }
        }

        foreach (var row in deletedRows)
        {
            row.PropertyChanged -= OnRowPropertyChanged;
            Rows.Remove(row);
            _selectedPaths.Remove(row.FullPath);
            _lastScanResult?.Entries.RemoveAll(
                entry => string.Equals(entry.Path, row.FullPath, StringComparison.OrdinalIgnoreCase));
        }

        UpdateSelectionSummary();
        UpdateSuggestionSummary();

        var resultLines = new List<string>
        {
            $"Deleted {deletedRows.Count}, failed {failures.Count}."
        };
        if (failures.Count > 0)
        {
            resultLines.Add(string.Empty);
            resultLines.Add("Failed files:");
            foreach (var (row, failure) in failures)
            {
                string reason = string.IsNullOrWhiteSpace(failure.FailureReason)
                    ? "Unknown reason"
                    : failure.FailureReason;
                resultLines.Add($"- {row.FullPath}: {reason}");
            }
        }

        string resultMessage = string.Join(Environment.NewLine, resultLines);
        StatusText = $"Deleted {deletedRows.Count}, failed {failures.Count}.";
        _dialogService.ShowMessage("Deletion result", resultMessage);
    }

    [RelayCommand]
    private void SelectSection(object? section)
    {
        if (section is Tier tier)
        {
            SetRowsSelected(Rows.Where(row => row.Tier == tier), true);
            return;
        }

        if (section is string name
            && Enum.TryParse<Tier>(name, ignoreCase: true, out var parsed))
        {
            SetRowsSelected(Rows.Where(row => row.Tier == parsed), true);
        }
    }

    private void SetRowsSelected(IEnumerable<FileRowViewModel> rows, bool isSelected)
    {
        _suppressSelectionUpdates = true;
        try
        {
            foreach (var row in rows)
            {
                row.IsSelected = isSelected;
                if (isSelected)
                {
                    _selectedPaths.Add(row.FullPath);
                }
                else
                {
                    _selectedPaths.Remove(row.FullPath);
                }
            }
        }
        finally
        {
            _suppressSelectionUpdates = false;
        }

        UpdateSelectionSummary();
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
            ReplaceRows(suggestions.Select(suggestion => new FileRowViewModel(suggestion)));
            UpdateSuggestionSummary();
            return;
        }

        SuggestionHeaderText = string.Empty;
        ShowSuggestionHeader = false;
        ShowNoSuggestionsMessage = false;

        var fileList = _shredService.BuildFileList(_lastScanResult!.Entries, sortOptions);
        ReplaceRows(fileList.DisplayedFiles.Select(file => new FileRowViewModel(file)));
    }

    private void ReplaceSkippedFiles(IEnumerable<SkippedFile> skippedFiles)
    {
        SkippedFiles.Clear();
        foreach (var skippedFile in skippedFiles)
        {
            SkippedFiles.Add(new SkippedFileViewModel(skippedFile));
        }

        SkippedCount = SkippedFiles.Count;
    }

    private void ReplaceRows(IEnumerable<FileRowViewModel> newRows)
    {
        foreach (var row in Rows)
        {
            row.PropertyChanged -= OnRowPropertyChanged;
        }

        Rows.Clear();
        foreach (var row in newRows)
        {
            row.IsSelected = _selectedPaths.Contains(row.FullPath);
            row.PropertyChanged += OnRowPropertyChanged;
            Rows.Add(row);
        }

        UpdateSelectionSummary();
    }

    private void OnRowPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FileRowViewModel.IsSelected) && sender is FileRowViewModel row)
        {
            if (row.IsSelected)
            {
                _selectedPaths.Add(row.FullPath);
            }
            else
            {
                _selectedPaths.Remove(row.FullPath);
            }

            if (!_suppressSelectionUpdates)
            {
                UpdateSelectionSummary();
            }
        }
    }

    private void UpdateSuggestionSummary()
    {
        if (!IsSuggestMode)
            return;

        if (Rows.Count > 0)
        {
            int establishedCount = Rows.Count(row => row.Tier == Tier.Established);
            int recentCount = Rows.Count(row => row.Tier == Tier.Recent);
            decimal reclaimableBytes = Rows.Sum(row => (decimal)row.SizeBytes);
            SuggestionHeaderText =
                $"{Rows.Count} suggestions " +
                $"({establishedCount} established, {recentCount} recent), " +
                $"~{FormatSize(reclaimableBytes)} reclaimable";
            ShowSuggestionHeader = true;
            ShowNoSuggestionsMessage = false;
        }
        else
        {
            SuggestionHeaderText = string.Empty;
            ShowSuggestionHeader = false;
            ShowNoSuggestionsMessage = true;
        }
    }

    private void UpdateSelectionSummary()
    {
        var selectedRows = Rows.Where(row => row.IsSelected).ToList();
        SelectedCount = selectedRows.Count;
        long selectedSizeBytes = 0;
        foreach (var row in selectedRows)
        {
            selectedSizeBytes += row.SizeBytes;
        }

        SelectedSizeText = FormatSize(selectedSizeBytes);
    }

    private static string FormatSize(decimal sizeBytes)
    {
        if (sizeBytes < 1024)
            return $"{sizeBytes.ToString("F0", CultureInfo.InvariantCulture)} B";
        if (sizeBytes < 1024m * 1024m)
            return $"{(sizeBytes / 1024m).ToString("F2", CultureInfo.InvariantCulture)} KB";
        if (sizeBytes < 1024m * 1024m * 1024m)
            return $"{(sizeBytes / (1024m * 1024m)).ToString("F2", CultureInfo.InvariantCulture)} MB";
        return $"{(sizeBytes / (1024m * 1024m * 1024m)).ToString("F2", CultureInfo.InvariantCulture)} GB";
    }

    private sealed class NullDialogService : IDialogService
    {
        public static NullDialogService Instance { get; } = new();

        public bool Confirm(string title, string message) => false;

        public void ShowMessage(string title, string message)
        {
        }
    }
}
