using System;
using Shred.Core.Models;
using System.Linq;

namespace Shred.Core.FileHandler;

public static class FileSorter
{
    /// <summary>
    /// Orders <paramref name="entries"/> by <see cref="SortOptions.Key"/>.
    /// Pure: it never mutates the input and returns a new sequence.
    /// </summary>
    public static IEnumerable<FileEntry> Sort(IEnumerable<FileEntry> entries, SortOptions options)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(options);

        var ordered = options.Key switch
        {
            SortKey.Touch => OrderBy(entries, entry => entry.LastTouchedUtc, options.Descending),
            SortKey.Size => OrderBy(entries, entry => entry.SizeBytes, options.Descending),
            SortKey.Created => OrderBy(entries, entry => entry.CreatedUtc, options.Descending),
            SortKey.Type => OrderByType(entries, options.Descending),
            _ => throw new ArgumentOutOfRangeException(
                nameof(options), options.Key, "Unsupported sort key.")
        };
        // this is the final stable order
        var sorted = ordered.ThenBy(entry => entry.Path, StringComparer.Ordinal);
        // Top is applied after sorting, before grouping
        return options.Top is int top ? sorted.Take(top) : sorted;
    }

    private static IOrderedEnumerable<FileEntry> OrderBy<TKey>(
        IEnumerable<FileEntry> entries,
        Func<FileEntry, TKey> keySelector,
        bool descending)
        => descending
            ? entries.OrderByDescending(keySelector)
            : entries.OrderBy(keySelector);

    private static IOrderedEnumerable<FileEntry> OrderByType(
        IEnumerable<FileEntry> entries,
        bool descending)
    {
        // type = extension (case-insensitive), then name (case-insensitive).
        // --desc flips both levels; the path tie-breaker stays ascending.
        var byExtension = descending
            ? entries.OrderByDescending(entry => entry.Extension, StringComparer.OrdinalIgnoreCase)
            : entries.OrderBy(entry => entry.Extension, StringComparer.OrdinalIgnoreCase);

        return descending
            ? byExtension.ThenByDescending(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            : byExtension.ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase);
    }
}
