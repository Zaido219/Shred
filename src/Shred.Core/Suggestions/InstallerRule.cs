using Shred.Core.Models;

namespace Shred.Core.Suggestions;

public sealed class InstallerRule : IDeletionRule
{
    private static readonly string[] _installerExtensions = [".exe", ".msi", ".iso"];
    public Reason? Evaluate(FileEntry fileEntry)
    {
        // compare extensions
        foreach (string extension in _installerExtensions)
        {
            if(string.Equals(fileEntry.Extension, extension, StringComparison.OrdinalIgnoreCase))
            {
                return new Reason
                {
                    RuleId = "installer",
                    Text = "Installer or disk-image file",
                    Weight = 2
                };
            }
        }

        return null;
    }

}