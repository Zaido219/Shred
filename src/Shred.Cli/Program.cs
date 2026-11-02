using Shred.Cli.Renderer;
using Shred.Core.Scanner;
using FileHandlerService = Shred.Core.FileHandler.FileHandler;
using Shred.Core.Models;

var scanner = new FileScanner();
var handler = new FileHandlerService();
var renderer = new ConsoleRenderer();
var filePath = KnownFolders.GetDefaultRoots();
var scanOptions = new ScanOptions();

if (args.Length == 0)
{
    // loop over the roots then feed them to scanner
    foreach (var path in filePath)
    {
        ScanResult scanResult = scanner.Scan(path, scanOptions);
        renderer.Render(handler.GroupByFolder(scanResult.Entries));
    }
}
else if (args.Contains("--verbose", StringComparer.OrdinalIgnoreCase))
{
    var pathArguments = args
    .Where(argument => !string.Equals(
        argument, "--verbose", StringComparison.OrdinalIgnoreCase))
    .ToArray();

    IEnumerable<string> paths = pathArguments.Length == 0
        ? filePath
        : pathArguments;

    var scannedCount = 0;
    var skippedCount = 0;

    foreach (var path in paths)
    {
        ScanResult scanResult = scanner.Scan(path, scanOptions);
        renderer.Render(handler.GroupByFolder(scanResult.Entries));

        scannedCount += scanResult.Entries.Count;
        skippedCount += scanResult.SkippedCount;

        foreach (var skippedFile in scanResult.SkippedFiles)
        {
            Console.WriteLine(
                $"Skipped '{skippedFile.FilePath}': {skippedFile.SkippedReason}");
        }
    }

    Console.WriteLine(
        $"Scanned {scannedCount} files, skipped {skippedCount} (see --verbose)");
}
else
{
    ScanResult scanResult = scanner.Scan(args[0], scanOptions);
    renderer.Render(handler.GroupByFolder(scanResult.Entries));
}