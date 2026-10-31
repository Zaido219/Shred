using Shred.Core.Models;
namespace Shred.Core.Scanner;

public interface IFileScanner
{
    IEnumerable<FileEntry> Scan(string directoryPath, ScanOptions scanOptions);
}