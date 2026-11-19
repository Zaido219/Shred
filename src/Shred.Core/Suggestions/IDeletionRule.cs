using Shred.Core.Models;

namespace Shred.Core.Suggestions;

public interface IDeletionRule
{
    Reason? Evaluate(FileEntry fileEntry);
}