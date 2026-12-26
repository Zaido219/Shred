using System.Windows;
using Shred.App;

namespace Shred.Wpf;

public sealed class WpfDialogService : IDialogService
{
    public bool Confirm(string title, string message)
    {
        return ShowDialog(title, message, isConfirmation: true) == true;
    }

    public void ShowMessage(string title, string message)
    {
        ShowDialog(title, message, isConfirmation: false);
    }

    private static bool? ShowDialog(string title, string message, bool isConfirmation)
    {
        var dialog = new DialogWindow(title, message, isConfirmation);
        if (Application.Current?.MainWindow is { IsVisible: true } owner)
        {
            dialog.Owner = owner;
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        else
        {
            dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        return dialog.ShowDialog();
    }
}
