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

    [RelayCommand]
    private void Scan()
    {
        Rows.Clear();

        var scanResult = _shredService.Scan(KnownFolders.GetDefaultRoots());
        var sortOptions = new SortOptions(SortKey.Touch, Descending: true, Top: null);
        var fileList = _shredService.BuildFileList(scanResult.Entries, sortOptions);

        foreach (var file in fileList.DisplayedFiles)
        {
            Rows.Add(new FileRowViewModel(file));
        }
    }
}
