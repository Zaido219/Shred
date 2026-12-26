using System.Windows;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace Shred.Wpf;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var window = new MainWindow();
        MainWindow = window;
        var backdrop = WindowBackdrop.IsSupported(WindowBackdropType.Mica)
            ? WindowBackdropType.Mica
            : WindowBackdropType.None;
        SystemThemeWatcher.Watch(window, backdrop, updateAccents: true);
        window.Show();
    }
}
