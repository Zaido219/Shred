using Shred.Core.Models;
namespace Shred.Core.Scanner;

public interface IFileScanner
{
    ScanResult Scan(
        string directoryPath,
        ScanOptions scanOptions,
        CancellationToken cancellationToken = default,
        IProgress<ScanProgress>? progress = null);
}