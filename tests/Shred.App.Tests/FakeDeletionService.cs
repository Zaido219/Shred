using Shred.Core.DeletionHandler;
using Shred.Core.Models;

namespace Shred.App.Tests;

internal sealed class FakeDeletionService : IDeletionService
{
    public List<FileEntry> ReceivedFiles { get; } = [];

    public int CallCount => ReceivedFiles.Count;

    public Func<FileEntry, RecycleBinMoveResult>? OnDelete { get; set; }

    public RecycleBinMoveResult SoftDelete(FileEntry fileEntry)
    {
        ReceivedFiles.Add(fileEntry);
        if (OnDelete is not null)
            return OnDelete(fileEntry);

        return new RecycleBinMoveResult(
            fileEntry.Path,
            RecycleBinMoveStatus.MovedToRecycleBin,
            DateTime.UtcNow);
    }
}
