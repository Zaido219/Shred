using Shred.Core.Models;

namespace Shred.Core.Suggestions;

public sealed class LargeFileRule : IDeletionRule
{
    private readonly SuggestionOptions _suggestionOptions;

    public LargeFileRule(SuggestionOptions suggestionOption)
    {
        _suggestionOptions = suggestionOption;
    }
    public Reason? Evaluate(FileEntry fileEntry)
    {

        //(over 1 GiB)
        if(fileEntry.SizeBytes >  _suggestionOptions.largeFileSize)
        {
            string formattedSize = FormatSize(fileEntry.SizeBytes);
            return new Reason
            {
                RuleId = "large",
                Text = $"Large file: {FormatSize(fileEntry.SizeBytes)}",
                Weight = 1
            };
        }

        return null;
    }

    private static string FormatSize(long sizeBytes)
    {
        if (sizeBytes < 1024) return $"{sizeBytes} B";
        if (sizeBytes < 1024 * 1024) return $"{sizeBytes / 1024.0:F2} KB";
        if (sizeBytes < 1024 * 1024 * 1024) return $"{sizeBytes / (1024.0 * 1024):F2} MB";
        return $"{sizeBytes / (1024.0 * 1024 * 1024):F2} GB";
    }
}