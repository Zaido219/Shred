using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Shred.Core.Models;
using Shred.Core.Services;

namespace Shred.App;

public partial class MainViewModel : ObservableObject
{
    private readonly ShredService _shredService;

    public MainViewModel() : this(new ShredService())
    {
    }

    public MainViewModel(ShredService shredService)
    {
        ArgumentNullException.ThrowIfNull(shredService);
        _shredService = shredService;
    }

    public ObservableCollection<FileRowViewModel> Rows { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ScanCommand))]
    private bool _isScanning;

    private bool CanScan() => !IsScanning;

    [RelayCommand(CanExecute = nameof(CanScan))]
    private async Task Scan()
    {
        IsScanning = true;
        try
        {
            var roots = KnownFolders.GetDefaultRoots();
            var fileList = await Task.Run(() =>
            {
                var scanResult = _shredService.Scan(roots);
                var sortOptions = new SortOptions(SortKey.Touch, Descending: true, Top: null);
                return _shredService.BuildFileList(scanResult.Entries, sortOptions);
            });

            Rows.Clear();
            foreach (var file in fileList.DisplayedFiles)
            {
                Rows.Add(new FileRowViewModel(file));
            }
        }
        finally
        {
            IsScanning = false;
        }
    }
}
