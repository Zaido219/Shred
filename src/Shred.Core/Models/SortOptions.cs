namespace Shred.Core.Models;

public sealed record SortOptions(SortKey Key, bool Descending, int? Top);
