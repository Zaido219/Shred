using Shred.App;

namespace Shred.Wpf;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : ShredFluentWindow
{
    public MainWindow()
    {
        InitializeComponent();
        InitializeFluentShell();
        DataContext = new MainViewModel(new WpfDialogService());
    }
}
