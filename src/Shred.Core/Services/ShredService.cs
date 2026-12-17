using Shred.Core.FileHandler;
using Shred.Core.Models;
using Shred.Core.Scanner;
using Shred.Core.Suggestions;
using FileHandlerService = Shred.Core.FileHandler.FileHandler;

namespace Shred.Core.Services;

public sealed class ShredService
{
    private readonly IFileScanner _scanner;
    private readonly IFileHandler _fileHandler;

    public ShredService(IFileScanner? scanner = null, IFileHandler? fileHandler = null)
    {
        _scanner = scanner ?? new FileScanner();
        _fileHandler = fileHandler ?? new FileHandlerService();
    }

    public ScanResult Scan(
        IEnumerable<string> roots,
        ScanOptions? scanOptions = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(roots);
        scanOptions ??= new ScanOptions();

        var result = new ScanResult();
        foreach (var root in roots)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ScanResult rootResult = _scanner.Scan(root, scanOptions, cancellationToken);
            result.Entries.AddRange(rootResult.Entries);
            result.SkippedFiles.AddRange(rootResult.SkippedFiles);
        }

        return result;
    }

    public FileListResult BuildFileList(IEnumerable<FileEntry> entries, SortOptions sortOptions)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(sortOptions);

        var sorted = FileSorter.Sort(entries, sortOptions).ToList();
        var grouped = _fileHandler.GroupByFolder(sorted).ToList();
        var displayedFiles = grouped.SelectMany(folder => folder).ToList();

        return new FileListResult(grouped, displayedFiles);
    }

    public List<Suggestion> Suggest(ScanResult scanResult, SuggestionOptions options, int? top = null)
    {
        ArgumentNullException.ThrowIfNull(scanResult);
        ArgumentNullException.ThrowIfNull(options);

        var suggestionEngine = new SuggestionEngine(options);
        var suggestions = suggestionEngine.Suggest(scanResult);
        return top is int count
            ? suggestions.Take(count).ToList()
            : suggestions;
    }
}
