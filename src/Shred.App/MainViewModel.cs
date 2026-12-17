using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Shred.App;

public partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private string _greeting = "Hello from Shred!";

    [RelayCommand]
    private void ChangeGreeting()
    {
        Greeting = $"Hello again at {DateTime.Now:HH:mm:ss}!";
    }
}
