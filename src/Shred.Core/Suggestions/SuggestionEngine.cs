namespace Shred.Core.Suggestions;

using Shred.Core.Models;

public record TieredFileEntries
{
    public IReadOnlyList<FileEntry> EstablishedFiles { get; set; }
    public IReadOnlyList<FileEntry> RecentFiles { get; set; }

    public TieredFileEntries(List<FileEntry> establishedFiles, List<FileEntry> recentFiles)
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
    public List<Suggestion> Suggest(ScanResult scanresult)
    {
        // split files
        TieredFileEntries tieredFileEntries = Split(scanresult);
        Dictionary<FileEntry, List<Reason>> establishedReasonsByFile = ApplyEstablishedRules(tieredFileEntries, scanresult);
        Dictionary<FileEntry, List<Reason>> recentsReasonsByFile = ApplyRecentRules(tieredFileEntries, scanresult);
        // suggestions from each tiers
        List<Suggestion> establishedFileSuggestions = BuildSuggestions(establishedReasonsByFile, Tier.Established);
        List<Suggestion> recentFileSuggestions = BuildSuggestions(recentsReasonsByFile, Tier.Recent);
        return establishedFileSuggestions
            .Concat(recentFileSuggestions)
            .OrderBy(suggestion => suggestion.tier)
            .ThenByDescending(suggestion => suggestion.TotalScore)
            .ThenBy(suggestion => suggestion.FileEntry.Path, StringComparer.Ordinal)
            .ToList();
    }
    private TieredFileEntries Split(ScanResult scanResult)
    {

        var recentFiles = new List<FileEntry>();
        var establishedFiles = new List<FileEntry>(); ; ; ; ; ; ; ;
        var cutOffUtc = (_clock.GetUtcNow() - TimeSpan.FromDays(_suggestionOptions.recentWindowDays)).UtcDateTime;

        foreach (FileEntry file in scanResult.Entries)
        {

            if (file.CreatedUtc >= cutOffUtc)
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
    private Dictionary<FileEntry, List<Reason>> ApplyEstablishedRules(
        TieredFileEntries tieredFileEntries,
        ScanResult scanResult)
    {
        // rules classes
        CopyNameRule copyNameRule = new CopyNameRule();
        InstallerRule installerRule = new InstallerRule();
        LargeFileRule largeFileRule = new LargeFileRule(_suggestionOptions);
        StaleRule staleRule = new StaleRule(_suggestionOptions, _clock);
        TempFileRule tempFileRule = new TempFileRule();
        ZeroByteRule zeroByteRule = new ZeroByteRule();
        // file and reasons pair
        // this will store each reasons(note: that its plural)
        // for each file
        Dictionary<FileEntry, List<Reason>> fileReasonPair = new Dictionary<FileEntry, List<Reason>>();

        foreach (var file in tieredFileEntries.EstablishedFiles)
        {
            List<Reason> foundReasons = new List<Reason>();
            // -Established gets all the single-file rules.
            Reason? copyName = copyNameRule.Evaluate(file);
            Reason? installer = installerRule.Evaluate(file);
            Reason? largeFile = largeFileRule.Evaluate(file);
            Reason? stale = staleRule.Evaluate(file);
            Reason? tempFile = tempFileRule.Evaluate(file);
            Reason? zeroByte = zeroByteRule.Evaluate(file);



            if (copyName != null)
            {
                foundReasons.Add(copyName);
            }
            if (installer != null)
            {
                foundReasons.Add(installer);
            }
            if (largeFile != null)
            {
                foundReasons.Add(largeFile);
            }
            if (stale != null)
            {
                foundReasons.Add(stale);
            }
            if (tempFile != null)
            {
                foundReasons.Add(tempFile);
            }
            if (zeroByte != null)
            {
                foundReasons.Add(zeroByte);
            }

            fileReasonPair.Add(file, foundReasons);
        }

        ApplyDuplicateRule(tieredFileEntries.EstablishedFiles, fileReasonPair, scanResult.SkippedFiles);

        return fileReasonPair;
    }

    private Dictionary<FileEntry, List<Reason>> ApplyRecentRules(TieredFileEntries tieredFileEntries, ScanResult scanResult)
    {
        // - Recent gets only the one-time rules: installer, temp, zero-byte, and copy-name
        // - Don’t apply stale or large-file rules to Recent
        // rules classes
        CopyNameRule copyNameRule = new CopyNameRule();
        InstallerRule installerRule = new InstallerRule();
        TempFileRule tempFileRule = new TempFileRule();
        ZeroByteRule zeroByteRule = new ZeroByteRule();
        // file and reasons pair
        // this will store each reasons(note: that its plural)
        // for each file
        Dictionary<FileEntry, List<Reason>> fileReasonPair = new Dictionary<FileEntry, List<Reason>>();

        foreach (var file in tieredFileEntries.RecentFiles)
        {
            List<Reason> foundReasons = new List<Reason>();
            // -Established gets all the single-file rules.
            Reason? copyName = copyNameRule.Evaluate(file);
            Reason? installer = installerRule.Evaluate(file);
            Reason? tempFile = tempFileRule.Evaluate(file);
            Reason? zeroByte = zeroByteRule.Evaluate(file);

            if (copyName != null)
            {
                foundReasons.Add(copyName);
            }
            if (installer != null)
            {
                foundReasons.Add(installer);
            }
            if (tempFile != null)
            {
                foundReasons.Add(tempFile);
            }
            if (zeroByte != null)
            {
                foundReasons.Add(zeroByte);
            }

            fileReasonPair.Add(file, foundReasons);
        }

        ApplyDuplicateRule(
            tieredFileEntries.RecentFiles,
            fileReasonPair,
            scanResult.SkippedFiles);

        return fileReasonPair;
    }

    private static void ApplyDuplicateRule(
        IReadOnlyList<FileEntry> files,
        Dictionary<FileEntry,
        List<Reason>> fileReasonPair,
        List<SkippedFile> skippedFiles)
    {
        //Collect reasons per file. For each single-file IDeletionRule, 
        // ...all Evaluate for each file and add any non-null Reason. Add the duplicate results’ reasons to the corresponding files too.
        var duplicates = DuplicateRule.FindDuplicates(files, skippedFiles);

        foreach (var duplicate in duplicates)
        {
            fileReasonPair[duplicate.File].Add(duplicate.Reason);
        }
    }

    private List<Suggestion> BuildSuggestions(Dictionary<FileEntry, List<Reason>> reasonMap, Tier tier)
    {
        var suggestionsList = new List<Suggestion>();

        // todo: use correct type for var in here
        foreach (var(file, reason) in reasonMap)
        {
            //Skip it if its reason list is empty
            if(reason.Count == 0) continue;
            //Create a Suggestion with the file, all its reasons, and its tier.
            Suggestion suggestion = new Suggestion(file)
            {
                Reasons = reason,
                tier = tier,
            };
            suggestion.confidence = MapConfidence(suggestion.TotalScore);
            //Use TotalScore to map confidence: 1–2 Low, 3–4 Medium, 5+ High.
            // ...Keep only suggestions whose confidence meets options.minimumConfidence.
            if((int)suggestion.confidence >= (int)_suggestionOptions.minimumConfidence)
            {
                suggestionsList.Add(suggestion);
            }
        }

        return suggestionsList;
    }

    private static Confidence MapConfidence(int score)
    {
        if (score >= 5)
            return Confidence.High;
        if (score >= 3)
            return Confidence.Medium;

        return Confidence.Low;
    }
}


//Build suggestions. Drop files with no reasons. 
// ...For the rest, set their file, reasons, and tier; Suggestion.TotalScore already sums the reason weights.
//Map score to confidence and filter. From the README’s thresholds: 1–2 → Low, 3–4 → Medium, 5+ → High. 