using Shred.Cli.Renderer;
using Shred.Core.Scanner;
using FileHandlerService = Shred.Core.FileHandler.FileHandler;

var downloadsPath = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
    "Downloads");

var rootPath = args.Length > 0 ? args[0] : downloadsPath;

if (!Directory.Exists(rootPath))
{
    Console.Error.WriteLine($"Directory not found: {rootPath}");
    return;
}

var scanner = new FileScanner();
var handler = new FileHandlerService(scanner);
var renderer = new ConsoleRenderer();

renderer.Render(handler.GroupByFolder(rootPath));