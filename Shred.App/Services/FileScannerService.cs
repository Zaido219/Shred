using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace Shred.App.Services
{
    /// <summary>
    /// Options controlling how a directory scan behaves.
    /// </summary>
    internal sealed class FileScanOptions
    {
        /// <summary>Scan subdirectories too.</summary>
        public bool Recursive { get; init; } = true;

        /// <summary>Include hidden files.</summary>
        public bool IncludeHidden { get; init; } = false;

        /// <summary>Include system files.</summary>
        public bool IncludeSystem { get; init; } = false;

        /// <summary>Follow symlinks / junctions. Off by default to avoid loops.</summary>
        public bool FollowReparsePoints { get; init; } = false;

        /// <summary>Search pattern, e.g. "*" or "*.log".</summary>
        public string SearchPattern { get; init; } = "*";
    }

    /// <summary>
    /// Scans directories and extracts raw <see cref="FileInfo"/> metadata.
    /// </summary>
    internal class FileScannerService
    {
        /// <summary>
        /// Lazily enumerates files under the given directories.
        /// Inaccessible directories and files are skipped silently.
        /// </summary>
        public IEnumerable<FileInfo> Scan(IEnumerable<string> directories, FileScanOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(directories);
            options ??= new FileScanOptions();

            var enumerationOptions = BuildEnumerationOptions(options);

            // Avoid scanning the same directory twice if the caller passes duplicates.
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var dir in directories)
            {
                if (string.IsNullOrWhiteSpace(dir))
                    continue;

                string fullPath;
                try
                {
                    fullPath = Path.GetFullPath(dir);
                }
                catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
                {
                    continue;
                }

                if (!Directory.Exists(fullPath) || !seen.Add(fullPath))
                    continue;

                var root = new DirectoryInfo(fullPath);

                // EnumerateFiles on DirectoryInfo yields FileInfo objects whose
                // metadata is already populated from the directory listing.
                foreach (var file in root.EnumerateFiles(options.SearchPattern, enumerationOptions))
                {
                    yield return file;
                }
            }
        }

        /// <summary>Convenience overload for a single directory.</summary>
        public IEnumerable<FileInfo> Scan(string directory, FileScanOptions? options = null)
            => Scan(new[] { directory }, options);

        /// <summary>
        /// Async version that runs the scan off the calling thread (useful from the UI)
        /// and supports cancellation.
        /// </summary>
        public async IAsyncEnumerable<FileInfo> ScanAsync(
            IEnumerable<string> directories,
            FileScanOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            // Pull items on a thread-pool thread so a big directory doesn't block the caller.
            using var enumerator = Scan(directories, options).GetEnumerator();

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                bool hasNext = await Task.Run(enumerator.MoveNext, cancellationToken).ConfigureAwait(false);
                if (!hasNext)
                    yield break;

                yield return enumerator.Current;
            }
        }

        /// <summary>Materializes a scan into a list.</summary>
        public Task<List<FileInfo>> ScanToListAsync(
            IEnumerable<string> directories,
            FileScanOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            return Task.Run(() =>
            {
                var results = new List<FileInfo>();
                foreach (var file in Scan(directories, options))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    results.Add(file);
                }
                return results;
            }, cancellationToken);
        }

        private static EnumerationOptions BuildEnumerationOptions(FileScanOptions options)
        {
            var skip = FileAttributes.None;

            if (!options.IncludeHidden) skip |= FileAttributes.Hidden;
            if (!options.IncludeSystem) skip |= FileAttributes.System;
            if (!options.FollowReparsePoints) skip |= FileAttributes.ReparsePoint;

            return new EnumerationOptions
            {
                RecurseSubdirectories = options.Recursive,
                IgnoreInaccessible = true,      // skip folders we can't read instead of throwing
                AttributesToSkip = skip,
                MatchCasing = MatchCasing.CaseInsensitive,
                ReturnSpecialDirectories = false
            };
        }
    }
}