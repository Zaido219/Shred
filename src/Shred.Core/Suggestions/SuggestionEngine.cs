namespace Shred.Core.Suggestions;
using Shred.Core.Models;

public record TieredFileEntries
{
    public IReadOnlyList<FileEntry> EstablishedFiles {get; set;}
    public IReadOnlyList<FileEntry> RecentFiles {get; set;}

    public  TieredFileEntries(List<FileEntry> establishedFiles,List<FileEntry> recentFiles)
    {
        EstablishedFiles = establishedFiles;
        RecentFiles = recentFiles;
    }
}
public class SuggestionEngine
{
    // inject suggestion options
    private SuggestionOptions _suggestionOptions;
    private readonly TimeProvider _clock;

    public SuggestionEngine(SuggestionOptions suggestionOptions, TimeProvider? clock = null)
    {
        _clock = clock ?? TimeProvider.System;
        _suggestionOptions = suggestionOptions;
    }
    public TieredFileEntries Orchestrate(ScanResult scanresult)
    {
        // split files
        TieredFileEntries tieredFileEntries = Split(scanresult);

        return tieredFileEntries;
    }
    private TieredFileEntries Split(ScanResult scanResult)
    {

        var recentFiles = new List<FileEntry>();
        var establishedFiles = new List<FileEntry>();;;;;;;;
        var cutOffUtc = (_clock.GetUtcNow() - TimeSpan.FromDays(_suggestionOptions.recentWindowDays)).UtcDateTime;

        foreach (FileEntry file in scanResult.Entries)
        {

            if(file.CreatedUtc >= cutOffUtc)
            {
                recentFiles.Add(file);
            }
            else
            {
                establishedFiles.Add(file);
            }
        }

        TieredFileEntries tieredFileEntries = new TieredFileEntries(establishedFiles, recentFiles);

        return tieredFileEntries;
    }
}