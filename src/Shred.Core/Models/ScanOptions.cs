namespace Shred.Core.Models;

public sealed record ScanOptions
{
    public bool IncludeHidden = false;
    public bool IncludeSystem = false;
}