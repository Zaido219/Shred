namespace Shred.App.Tests;

internal sealed class FakeDialogService : IDialogService
{
    public bool ConfirmResult { get; set; } = true;

    public List<(string Title, string Message)> ConfirmCalls { get; } = [];

    public List<(string Title, string Message)> Messages { get; } = [];

    public bool Confirm(string title, string message)
    {
        ConfirmCalls.Add((title, message));
        return ConfirmResult;
    }

    public void ShowMessage(string title, string message)
    {
        Messages.Add((title, message));
    }
}
