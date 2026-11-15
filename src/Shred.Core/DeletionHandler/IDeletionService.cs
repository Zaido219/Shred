namespace Shred.Core.DeletionHandler;
using Shred.Core.Models;

public interface IDeletionService
{
    RecycleBinMoveResult SoftDelete(FileEntry fileEntry);
}