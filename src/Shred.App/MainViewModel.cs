using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Shred.App;

public partial class MainViewModel : ObservableObject
{
    public const int FakeFolderCount = 200;
    public const int FakeRowCount = 5_000;

    [ObservableProperty]
    private string _greeting = "Hello from Shred!";

    public ObservableCollection<FakeFileRow> FakeRows { get; } = GenerateFakeRows();

    [RelayCommand]
    private void ChangeGreeting()
    {
        Greeting = $"Hello again at {DateTime.Now:HH:mm:ss}!";
    }

    private static ObservableCollection<FakeFileRow> GenerateFakeRows()
    {
        var rows = new ObservableCollection<FakeFileRow>();
        var random = new Random(42);
        var extensions = new[] { ".txt", ".pdf", ".jpg", ".png", ".zip", ".exe", ".docx", ".mp4" };

        for (var folderIndex = 0; folderIndex < FakeFolderCount; folderIndex++)
        {
            var folder = $@"C:\Fake\Folder {folderIndex + 1:000}";
            var rowsInFolder = FakeRowCount / FakeFolderCount;
            if (folderIndex < FakeRowCount % FakeFolderCount)
                rowsInFolder++;

            for (var fileIndex = 0; fileIndex < rowsInFolder; fileIndex++)
            {
                var extension = extensions[random.Next(extensions.Length)];
                rows.Add(new FakeFileRow($"file_{(fileIndex + 1):000}{extension}", folder));
            }
        }

        return rows;
    }
}
