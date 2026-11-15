namespace Shred.Core.DeletionHandler;

using Shred.Core.Models;

public sealed class DeletionService : IDeletionService
{
    private readonly IRecycleBin _recycleBin;

    public DeletionService()
        : this(new WindowsRecycleBin())
    {
    }

    public DeletionService(IRecycleBin recycleBin)
    {
        ArgumentNullException.ThrowIfNull(recycleBin);
        _recycleBin = recycleBin;
    }

    public RecycleBinMoveResult SoftDelete(FileEntry fileEntry)
    {
        ArgumentNullException.ThrowIfNull(fileEntry);

        string filePath = fileEntry.Path;
        if (_recycleBin.TryMoveToRecycleBin(filePath, out var failureReason))
        {
            return new RecycleBinMoveResult(
                filePath,
                RecycleBinMoveStatus.MovedToRecycleBin,
                DateTime.UtcNow);
        }

        return new RecycleBinMoveResult(
            filePath,
            RecycleBinMoveStatus.Failed,
            null,
            failureReason);
    }
}