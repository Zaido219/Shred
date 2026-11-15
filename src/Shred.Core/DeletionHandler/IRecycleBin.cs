namespace Shred.Core.DeletionHandler;

public interface IRecycleBin
{
    bool TryMoveToRecycleBin(string path, out string? failureReason);
}
