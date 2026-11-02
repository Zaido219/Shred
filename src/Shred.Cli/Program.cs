using Shred.Cli.Renderer;
using Shred.Core.Scanner;
using FileHandlerService = Shred.Core.FileHandler.FileHandler;
using Shred.Core.Models;

var scanner = new FileScanner();
var handler = new FileHandlerService(scanner);
var renderer = new ConsoleRenderer();
var filePath = KnownFolders.GetDefaultRoots();
var scanOptions = new ScanOptions();

if(args.Length == 0)
{
    // loop over the roots then feed them to scanner
    foreach (var path in filePath)
    {
        ScanResult scanResult = scanner.Scan(path, scanOptions);
        renderer.Render(handler.GroupByFolder(path, scanOptions));
    }
}
else
{
    renderer.Render(handler.GroupByFolder(args[0], scanOptions));
}