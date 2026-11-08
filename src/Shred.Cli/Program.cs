using Shred.Cli.Renderer;
using Shred.Core.FileHandler;
using Shred.Core.Models;
using Shred.Core.Scanner;
using FileHandlerService = Shred.Core.FileHandler.FileHandler;

var scanner = new FileScanner();
var handler = new FileHandlerService();
var renderer = new ConsoleRenderer();
var scanOptions = new ScanOptions();

string? rootPath = null;
bool isVerbose = false;
bool isDesc = false;
SortKey? sortKey = null;
int? top = null;

void Fail(string message)
{
    Console.WriteLine(
        $"Error: {message} Usage: shred [path] [--sort touch|size|type|created] [--desc] [--top N] [--verbose]");
    Environment.ExitCode = 1;
}

static bool TryParseSortKey(string value, out SortKey key)
{
    switch (value.ToLowerInvariant())
    {
        case "touch": key = SortKey.Touch; return true;
        case "size": key = SortKey.Size; return true;
        case "type": key = SortKey.Type; return true;
        case "created": key = SortKey.Created; return true;
        default: key = default; return false;
    }
}

// ---- argument parsing (T3.6) ----
for (int i = 0; i < args.Length; i++)
{
    var arg = args[i];

    switch (arg.ToLowerInvariant())
    {
        case "--verbose":
            isVerbose = true;
            break;

        case "--desc":
            isDesc = true;
            break;

        case "--sort":
            if (i + 1 >= args.Length || !TryParseSortKey(args[i + 1], out var parsedKey))
            {
                Fail("--sort needs one of: touch, size, type, created.");
                return;
            }
            sortKey = parsedKey;
            i++; // skip the value we just consumed
            break;

        case "--top":
            if (i + 1 >= args.Length
                || !int.TryParse(args[i + 1], out var parsedTop)
                || parsedTop <= 0)
            {
                Fail("--top needs a positive whole number.");
                return;
            }
            top = parsedTop;
            i++;
            break;

        default:
            if (arg.StartsWith("--"))
            {
                Fail($"unknown option '{arg}'.");
                return;
            }
            if (rootPath is not null)
            {
                Fail($"unexpected extra argument '{arg}'.");
                return;
            }
            rootPath = arg; // first non-flag argument is the root path
            break;
    }
}

// ---- scan ----
IEnumerable<string> roots = rootPath is null
    ? KnownFolders.GetDefaultRoots()
    : new[] { rootPath };

var allEntries = new List<FileEntry>();
var skippedCount = 0;

foreach (var root in roots)
{
    ScanResult scanResult = scanner.Scan(root, scanOptions);
    allEntries.AddRange(scanResult.Entries);
    skippedCount += scanResult.SkippedCount;

    if (isVerbose)
    {
        foreach (var skippedFile in scanResult.SkippedFiles)
        {
            Console.WriteLine(
                $"Skipped '{skippedFile.FilePath}': {skippedFile.SkippedReason}");
        }
    }
}

// ---- sort -> top -> group -> render ----
// No --sort means the Iteration 1 default: touch, newest first.
var sortOptions = new SortOptions(
    sortKey ?? SortKey.Touch,
    sortKey is null || isDesc,
    top);

var sorted = FileSorter.Sort(allEntries, sortOptions);
renderer.Render(handler.GroupByFolder(sorted), sortOptions, allEntries.Count);

Console.WriteLine(
    $"Scanned {allEntries.Count} files, skipped {skippedCount}" +
    (isVerbose ? "" : " (see --verbose)"));