namespace Shred.App;

public interface IDialogService
{
    bool Confirm(string title, string message);

    void ShowMessage(string title, string message);
}
