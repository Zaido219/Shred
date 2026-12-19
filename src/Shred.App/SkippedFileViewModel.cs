using Shred.Core.Models;

namespace Shred.App;

public sealed class SkippedFileViewModel
{
    public SkippedFileViewModel(SkippedFile skippedFile)
    {
        ArgumentNullException.ThrowIfNull(skippedFile);

        FilePath = skippedFile.FilePath;
        Reason = skippedFile.SkippedReason;
    }

    public string FilePath { get; }

    public string Reason { get; }
}
