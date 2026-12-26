using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Shred.Wpf;

/// <summary>
/// Modal, WPF-UI styled dialog used for confirmation and message prompts.
/// </summary>
public partial class DialogWindow : ShredFluentWindow
{
    public DialogWindow(string title, string message, bool isConfirmation)
    {
        DialogTitle = title;
        Message = message;
        IsConfirmation = isConfirmation;
        ConfirmCommand = new SimpleCommand(() => DialogResult = true);
        OkCommand = new SimpleCommand(() => DialogResult = true);
        CancelCommand = new SimpleCommand(() => DialogResult = false);

        InitializeComponent();
        InitializeFluentShell();
        Title = title;
        DataContext = this;
    }

    public string DialogTitle { get; }

    public string Message { get; }

    public bool IsConfirmation { get; }

    public bool IsMessage => !IsConfirmation;

    public ICommand ConfirmCommand { get; }

    public ICommand OkCommand { get; }

    public ICommand CancelCommand { get; }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);

        // Keep keyboard focus on the safe choice for confirmation prompts.
        var safeButton = FindVisualDescendantByTag(this, IsConfirmation ? "Cancel" : "Ok");
        safeButton?.Focus();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        if (e.Key == Key.Escape && !e.Handled)
        {
            e.Handled = true;
            DialogResult = false;
        }
    }

    private static FrameworkElement? FindVisualDescendantByTag(DependencyObject root, object tag)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is FrameworkElement element && Equals(element.Tag, tag))
            {
                return element;
            }

            var match = FindVisualDescendantByTag(child, tag);
            if (match is not null)
            {
                return match;
            }
        }

        return null;
    }

    private sealed class SimpleCommand : ICommand
    {
        private readonly Action _execute;

        public SimpleCommand(Action execute)
        {
            _execute = execute;
        }

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => _execute();
    }
}
