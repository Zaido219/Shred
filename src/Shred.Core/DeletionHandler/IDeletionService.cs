namespace Shred.Core.DeletionHandler;

interface IDeletionHandler
{
    void SoftDelete(string filePath);
}