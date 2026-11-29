using Shred.Core.Models;
using System.Text.RegularExpressions;


namespace Shred.Core.Suggestions;

public sealed class CopyNameRule : IDeletionRule
{
    // regex to check for filenames that denotes duplicate
    private static readonly Regex regex = new Regex(@"^(?<base>.+?)(?:\s+\(\d+\)|\s+-\s+Copy(?:\s+\(\d+\))?)(?<extension>\.[^.]+)?$", RegexOptions.IgnoreCase);
    public Reason? Evaluate(FileEntry fileEntry)
    {
        if (regex.IsMatch(fileEntry.Name))
        {
            return new Reason
            {
                RuleId = "copy",
                Text = "Filename resembles a copy",
                Weight = 2
            };
        }

        return null;
    }
}