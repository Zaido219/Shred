// SuggestionOptions configure the suggestion engine's "sieve": thresholds
// control rule matching and Recent/Established tiering, while minimum confidence
// filters the results. Rules provide the human-readable reasons for matches.
namespace Shred.Core.Models;


public sealed record SuggestionOptions
{
    public int staleDays {get; init;} = 180;
    // file sized will be passed as bytes for easier math
    // this also matches what file entry already does
    public long largeFileSize{get; init;} = 1L << 30;
    public int recentWindowDays {get; init;} = 30;
    public Confidence minimumConfidence {get; init;} = Confidence.Medium;
}