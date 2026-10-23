using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Shred.App.Core.Models;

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
    /// Scans directories and extracts raw file metadata as <see cref="FileMetadata"/>.
    /// </summary>
    internal class FileScannerService
    {
        private const string ZoneIdentifierStream = ":Zone.Identifier";

        /// <summary>
        /// Lazily enumerates files under the given directories and maps each one
        /// to a <see cref="FileMetadata"/>. Inaccessible directories and files
        /// that disappear mid-scan are skipped silently.
        /// </summary>
        public IEnumerable<FileMetadata> Scan(IEnumerable<string> directories, FileScanOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(directories);
            options ??= new FileScanOptions();

            var enumerationOptions = BuildEnumerationOptions(options);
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

                foreach (var file in root.EnumerateFiles(options.SearchPattern, enumerationOptions))
                {
                    var metadata = ToMetadata(file);
                    if (metadata is not null)
                        yield return metadata;
                }
            }
        }

        /// <summary>Convenience overload for a single directory.</summary>
        public IEnumerable<FileMetadata> Scan(string directory, FileScanOptions? options = null)
            => Scan(new[] { directory }, options);

        /// <summary>
        /// Async version that pulls results off the calling thread (useful from the UI)
        /// and supports cancellation.
        /// </summary>
        public async IAsyncEnumerable<FileMetadata> ScanAsync(
            IEnumerable<string> directories,
            FileScanOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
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
        public Task<List<FileMetadata>> ScanToListAsync(
            IEnumerable<string> directories,
            FileScanOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            return Task.Run(() =>
            {
                var results = new List<FileMetadata>();
                foreach (var file in Scan(directories, options))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    results.Add(file);
                }
                return results;
            }, cancellationToken);
        }

        /// <summary>
        /// Maps a <see cref="FileInfo"/> to a <see cref="FileMetadata"/>.
        /// Returns null if the file can't be read (deleted, locked down, etc.).
        /// </summary>
        private static FileMetadata? ToMetadata(FileInfo file)
        {
            try
            {
                return new FileMetadata
                {
                    FilePath = file.FullName,
                    FileSizeBytes = file.Length,
                    CreationTime = file.CreationTime,
                    LastAccessTime = file.LastAccessTime,
                    Extension = file.Extension,
                    HasZoneIdentifier = HasZoneIdentifier(file.FullName)
                };
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        /// <summary>
        /// Checks for the NTFS "Zone.Identifier" alternate data stream (the
        /// "Mark of the Web" Windows adds to downloaded files).
        /// Always false on non-Windows platforms.
        /// </summary>
        private static bool HasZoneIdentifier(string filePath)
        {
            if (!OperatingSystem.IsWindows())
                return false;

            try
            {
                return File.Exists(filePath + ZoneIdentifierStream);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return false;
            }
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
                IgnoreInaccessible = true,
                AttributesToSkip = skip,
                MatchCasing = MatchCasing.CaseInsensitive,
                ReturnSpecialDirectories = false
            };
        }
    }
}