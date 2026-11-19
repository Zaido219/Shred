namespace Shred.Core.Suggestions;
using Shred.Core.Models;
public sealed class StaleRule : IDeletionRule
{
    private readonly SuggestionOptions _suggestionOptions;
    private readonly TimeProvider _clock;

    public StaleRule(SuggestionOptions suggestionOptions, TimeProvider? clock = null)
    {
        _suggestionOptions = suggestionOptions;
        _clock = clock ?? TimeProvider.System;
    }
    public Reason? Evaluate(FileEntry fileEntry)
    {
        // not touched in 180+ days
       var cutOffUtc = (_clock.GetUtcNow() - TimeSpan.FromDays(_suggestionOptions.staleDays)).UtcDateTime;

        if(fileEntry.LastTouchedUtc <=  cutOffUtc)
        {
            return new Reason
            {
                RuleId = "stale",
                Text = $"Not touched for at least {_suggestionOptions.staleDays} days",
                Weight = 1
            };
        }

        return null;
    }
}