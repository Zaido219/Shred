using Shred.Core.Models;

namespace Shred.Cli;

public sealed record CommandLineOptions(
    string? RootPath,
    bool IsVerbose,
    bool IsDescending,
    SortKey? SortKey,
    int? Top,
    bool IsDryRun,
    bool IsDelete,
    bool IsSuggest = false,
    Confidence MinimumConfidence = Confidence.Medium
    );

public static class CommandLineParser
{
    public static bool TryParse(
        string[] args,
        out CommandLineOptions? options,
        out string? error)
    {
        ArgumentNullException.ThrowIfNull(args);

        string? rootPath = null;
        bool isVerbose = false;
        bool isDescending = false;
        SortKey? sortKey = null;
        int? top = null;
        bool isDryRun = false;
        bool isDelete = false;
        bool isSuggest = false;
        bool hasMinimumConfidence = false;
        Confidence minimumConfidence = Confidence.Medium;

        for (int i = 0; i < args.Length; i++)
        {
            var arg = args[i];

            switch (arg.ToLowerInvariant())
            {
                case "--verbose":
                    isVerbose = true;
                    break;

                case "--desc":
                    isDescending = true;
                    break;

                case "--sort":
                    if (i + 1 >= args.Length || !TryParseSortKey(args[i + 1], out var parsedKey))
                    {
                        options = null;
                        error = "--sort needs one of: touch, size, type, created.";
                        return false;
                    }
                    sortKey = parsedKey;
                    i++;
                    break;

                case "--top":
                    if (i + 1 >= args.Length
                        || !int.TryParse(args[i + 1], out var parsedTop)
                        || parsedTop <= 0)
                    {
                        options = null;
                        error = "--top needs a positive whole number.";
                        return false;
                    }
                    top = parsedTop;
                    i++;
                    break;
                
                case "--dry-run":
                    isDryRun = true;
                    break;
                
                case "--delete":
                    isDelete = true;
                    break;

                case "--suggest":
                    isSuggest = true;
                    break;

                case "--min-confidence":
                    if (i + 1 >= args.Length
                        || !TryParseConfidence(args[i + 1], out minimumConfidence))
                    {
                        options = null;
                        error = "--min-confidence needs one of: low, medium, high.";
                        return false;
                    }
                    hasMinimumConfidence = true;
                    i++;
                    break;

                default:
                    if (arg.StartsWith("--"))
                    {
                        options = null;
                        error = $"unknown option '{arg}'.";
                        return false;
                    }
                    if (rootPath is not null)
                    {
                        options = null;
                        error = $"unexpected extra argument '{arg}'.";
                        return false;
                    }
                    rootPath = arg;
                    break;
            }
        }
        if(isDryRun && isDelete)
        {
            options = null;
            error = "--delete and --dry-run cannot be used together";

            return false;
        }

        if (hasMinimumConfidence && !isSuggest)
        {
            options = null;
            error = "--min-confidence can only be used with --suggest.";
            return false;
        }

        if (isSuggest && (sortKey is not null || isDescending))
        {
            options = null;
            error = "--suggest cannot be used with --sort or --desc.";
            return false;
        }

        if (isSuggest && (isDelete || isDryRun))
        {
            options = null;
            error = "--suggest cannot be used with --delete or --dry-run.";
            return false;
        }

        options = new CommandLineOptions(
            rootPath,
            isVerbose,
            isDescending,
            sortKey,
            top,
            isDryRun,
            isDelete,
            isSuggest,
            minimumConfidence);
        error = null;
        return true;
    }

    private static bool TryParseSortKey(string value, out SortKey key)
    {
        switch (value.ToLowerInvariant())
        {
            case "touch": key = SortKey.Touch; return true;
            case "size": key = SortKey.Size; return true;
            case "type": key = SortKey.Type; return true;
            case "created": key = SortKey.Created; return true;
            default: key = default; return false;
        }
    }

    private static bool TryParseConfidence(string value, out Confidence confidence)
    {
        switch (value.ToLowerInvariant())
        {
            case "low": confidence = Confidence.Low; return true;
            case "medium": confidence = Confidence.Medium; return true;
            case "high": confidence = Confidence.High; return true;
            default: confidence = default; return false;
        }
    }
}
