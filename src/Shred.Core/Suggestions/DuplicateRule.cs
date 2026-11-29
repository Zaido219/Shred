using Shred.Core.Models;
using System.Security.Cryptography;
using System.IO;

namespace Shred.Core.Suggestions;

// this compares multiple files to find duplicates
public sealed class DuplicateRule
{

    public static List<(FileEntry File, Reason Reason)> FindDuplicates(
        IEnumerable<FileEntry> fileEntries,
        List<SkippedFile> skippedFiles)
    {
        var hashedGroups = CreateHashedGroups(CreateBuckets(fileEntries), skippedFiles);
        var duplicates = new List<(FileEntry File, Reason Reason)>();

        foreach (var groupsByHash in hashedGroups.Values)
        {
            foreach (var files in groupsByHash.Values)
            {
                if (files.Count < 2)
                {
                    continue;
                }

                List<FileEntry> orderedFiles = files
                    .OrderBy(file => file.CreatedUtc)
                    .ThenBy(file => file.Path, StringComparer.Ordinal)
                    .ToList();
                FileEntry keptFile = orderedFiles[0];

                foreach (FileEntry duplicateFile in orderedFiles.Skip(1))
                {
                    duplicates.Add((duplicateFile, new Reason
                    {
                        RuleId = "duplicate",
                        Text = $"Exact duplicate; keeping '{keptFile.Path}'",
                        Weight = 3
                    }));
                }
            }
        }

        return duplicates;
    }

    public static Dictionary<long, Dictionary<string, List<FileEntry>>> CreateHashedGroups(
        Dictionary<long, List<FileEntry>> buckets,
        List<SkippedFile> skippedFiles)
    {
        var groupsBySize = new Dictionary<long, Dictionary<string, List<FileEntry>>>();

        foreach (var bucket in buckets)
        {
            if (bucket.Value.Count < 2)
            {
                continue;
            }

            var filesByHash = new Dictionary<string, List<FileEntry>>();

            foreach (FileEntry file in bucket.Value)
            {
                if (!TryComputeHash(file, out string hash, out string skippedReason))
                {
                    skippedFiles.Add(new SkippedFile
                    {
                        FilePath = file.Path,
                        SkippedReason = skippedReason
                    });
                    continue;
                }

                if (!filesByHash.TryGetValue(hash, out var matchingFiles))
                {
                    matchingFiles = new List<FileEntry>();
                    filesByHash.Add(hash, matchingFiles);
                }

                matchingFiles.Add(file);
            }

            if (filesByHash.Count > 0)
            {
                groupsBySize.Add(bucket.Key, filesByHash);
            }
        }

        return groupsBySize;
    }

    private static bool TryComputeHash(FileEntry file, out string hash, out string skippedReason)
    {
        try
        {
            using FileStream stream = File.OpenRead(file.Path);
            hash = Convert.ToHexString(SHA256.HashData(stream));
            skippedReason = string.Empty;
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            hash = string.Empty;
            skippedReason = nameof(UnauthorizedAccessException);
            return false;
        }
        catch (IOException)
        {
            hash = string.Empty;
            skippedReason = nameof(IOException);
            return false;
        }
    }
    public static Dictionary<long, List<FileEntry>> CreateBuckets(IEnumerable<FileEntry> fileEntries)
    {
        Dictionary<long, List<FileEntry>> buckets = new Dictionary<long, List<FileEntry>>();

        foreach (FileEntry file in fileEntries)
        {
            if (!buckets.TryGetValue(file.SizeBytes, out var list))
            {
                list = new List<FileEntry>();
                list.Add(file);

                buckets[file.SizeBytes] = list;
            }
            else
            {
                buckets[file.SizeBytes].Add(file);
            }
        }

        return buckets;

    }
}