namespace Shred.Core.DeletionHandler;
using Shred.Core.Models;

interface IDeletionHandler
{
    void SoftDelete(FileEntry fileEntry);
}