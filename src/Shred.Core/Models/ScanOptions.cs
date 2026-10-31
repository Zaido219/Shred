namespace Shred.Core.Models;

public sealed record ScanOptions
{
    bool IncludeHidden = false;
    bool IncludeSystem = false;
}