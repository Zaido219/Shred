using Shred.Core.Models;

namespace Shred.Core.Suggestions;

public sealed class ZeroByteRule : IDeletionRule
{
    public Reason? Evaluate(FileEntry fileEntry)
    {
        if(fileEntry.SizeBytes == 0)
        {
            return new Reason
                {
                    RuleId = "zero-bytes",
                    Text = "Zero Bytes",
                    Weight = 2
                };
        }

        return null;
    }
}