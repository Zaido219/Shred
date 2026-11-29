using Shred.Core.Models;

namespace Shred.Core.Suggestions;

public sealed class TempFileRule : IDeletionRule
{
    private static readonly string[] _tempFileExtension = [".tmp", ".crdownload", ".part"];

    public Reason? Evaluate(FileEntry fileEntry)
    {
        // compare extension
        foreach (string extension in _tempFileExtension)
        {
            if(string.Equals(fileEntry.Extension, extension, StringComparison.OrdinalIgnoreCase))
            {
                return new Reason
                {
                    RuleId = "temp",
                    Text = "Temporary File",
                    Weight = 3
                };
            }
        }

        return null;
    }
}