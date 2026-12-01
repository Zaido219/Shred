using Shred.Cli;
using Shred.Cli.Renderer;
using Shred.Core.FileHandler;
using Shred.Core.Models;
using Shred.Core.Scanner;
using FileHandlerService = Shred.Core.FileHandler.FileHandler;
using Shred.Core.DeletionHandler;
using Shred.Core.Suggestions;

var scanner = new FileScanner();
var handler = new FileHandlerService();
var renderer = new ConsoleRenderer();
var scanOptions = new ScanOptions();
var deleteHandler = new DeletionService();

void Fail(string message)
{
    Console.WriteLine(
        $"Error: {message} Usage: shred [path] [--sort touch|size|type|created] [--desc] [--top N] [--verbose] [--suggest] [--min-confidence low|medium|high] [--dry-run|--delete]");
    Environment.ExitCode = 1;
}

// ---- argument parsing (T3.6) ----
if (!CommandLineParser.TryParse(args, out var parsedArguments, out var parseError))
{
    Fail(parseError!);
    return;
}

var rootPath = parsedArguments!.RootPath;
var isVerbose = parsedArguments.IsVerbose;
var isDesc = parsedArguments.IsDescending;
var sortKey = parsedArguments.SortKey;
var top = parsedArguments.Top;
var isDryRun = parsedArguments.IsDryRun;
var isDelete = parsedArguments.IsDelete;
var isSuggest = parsedArguments.IsSuggest;
var minimumConfidence = parsedArguments.MinimumConfidence;

// ---- scan ----
IEnumerable<string> roots = rootPath is null
    ? KnownFolders.GetDefaultRoots()
    : new[] { rootPath };

var allEntries = new List<FileEntry>();
var allSkippedFiles = new List<SkippedFile>();
var skippedCount = 0;

foreach (var root in roots)
{
    ScanResult scanResult = scanner.Scan(root, scanOptions);
    allEntries.AddRange(scanResult.Entries);
    allSkippedFiles.AddRange(scanResult.SkippedFiles);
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

if (isSuggest)
{
    var suggestionEngine = new SuggestionEngine(new SuggestionOptions
    {
        minimumConfidence = minimumConfidence
    });
    var suggestions = suggestionEngine
        .Suggest(new ScanResult { Entries = allEntries, SkippedFiles = allSkippedFiles })
        .Take(top ?? int.MaxValue)
        .ToList();

    renderer.RenderSuggestions(suggestions);
    Console.WriteLine(
        $"Scanned {allEntries.Count} files, skipped {skippedCount}" +
        (isVerbose ? "" : " (see --verbose)"));
    return;
}

// ---- sort -> top -> group -> render ----
// No --sort means the Iteration 1 default: touch, newest first.
var sortOptions = new SortOptions(
    sortKey ?? SortKey.Touch,
    sortKey is null || isDesc,
    top);

var sorted = FileSorter.Sort(allEntries, sortOptions);

var grouped = handler.GroupByFolder(sorted).ToList();
var displayedFiles = grouped.SelectMany(folder => folder).ToList();

renderer.Render(grouped, sortOptions, allEntries.Count);
// check flags
// if isDryRun is true mocked a deletion only
if (isDryRun)
{
    bool confirmation = false;
    // get user choice
    FileEntry? selectedFile = renderer.ReadUserChoice(displayedFiles);
    string question = $"Do you really want to move this file to recycle bin {selectedFile}";
    confirmation = ConsoleRenderer.AskYesNo(question);

    if (confirmation)
    {
        Console.WriteLine($"[DRY RUN] Moving file to recycle bin {selectedFile}.");
    }
    else
    {
        Console.WriteLine("[DRY RUN] Cancelled no changes to file/s");
        return;
    }
}
// if isDelete is true moved selected file to recycle bin
if (isDelete)
{
    bool confirmation = false;
    // get user choice
    FileEntry? selectedFile = renderer.ReadUserChoice(displayedFiles);
    // user confirmation
    string question = $"Do you really want to move this file to recycle bin {selectedFile}";
    confirmation = ConsoleRenderer.AskYesNo(question);
    // todo: nested if
    if (confirmation)
    {
        RecycleBinMoveResult moveResult = new RecycleBinMoveResult();

        Console.WriteLine($"Moving file to recycle bin {selectedFile}.");
        if(selectedFile is null)
        {
            Console.WriteLine("Selected file can't be null");
            return;
        }
        moveResult = deleteHandler.SoftDelete(selectedFile);

        if(moveResult.Status == RecycleBinMoveStatus.MovedToRecycleBin)
        {
            Console.WriteLine($"[{moveResult.MovedAtUtc}] Moved {selectedFile.Name} from {moveResult.OriginalPath} to RecycleBin.");
        }
        else if(moveResult.Status == RecycleBinMoveStatus.Failed)
        {
            Console.WriteLine($"[{moveResult.MovedAtUtc}] Cannot moved {selectedFile} from {moveResult.OriginalPath} to RecycleBin. Status {moveResult.FailureReason}");
        }
    }
    else
    {
        Console.WriteLine("Cancelled no changes to file/s");
        return;
    }
}

Console.WriteLine(
    $"Scanned {allEntries.Count} files, skipped {skippedCount}" +
    (isVerbose ? "" : " (see --verbose)"));