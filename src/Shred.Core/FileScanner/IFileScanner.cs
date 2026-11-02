using Shred.Core.Models;
namespace Shred.Core.Scanner;

public interface IFileScanner
{
    IEnumerable<ScanResult> Scan(string directoryPath, ScanOptions scanOptions);
}