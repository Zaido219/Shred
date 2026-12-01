using Shred.Core.Models;
namespace Shred.Cli.Renderer;

public sealed class ConsoleRenderer : IConsoleRenderer
{
    public void Render(IEnumerable<IGrouping<string, FileEntry>> folders, SortOptions sortOptions, int totalScannedFiles)
    {
        //header string
        string sortKey = sortOptions.Key.ToString().ToLowerInvariant();
        string sortOrder = sortOptions.Descending ? "desc" : "asc";
        string topInfo = sortOptions.Top.HasValue ? $"top {sortOptions.Top.Value} of " : "";
        Console.WriteLine($"Sorted by {sortKey} ({sortOrder}), showing {topInfo}{totalScannedFiles:N0} files");

        // files are going to be numbered
        int num = 1;
        foreach (var folder in folders)
        {
            Console.WriteLine($"{folder.Key} ({folder.Count()} files)");
            foreach (var file in folder)
            {
                // format size to human readable format
                string sizeFormatted = FormatSize(file.SizeBytes);
                Console.WriteLine(
                    $"  {num}.{file.ModifiedUtc:yyyy-MM-dd}  {sizeFormatted}  {file.Name}");

                num += 1;
            }
        }
    }

    public void RenderSuggestions(IReadOnlyList<Suggestion> suggestions)
    {
        ArgumentNullException.ThrowIfNull(suggestions);

        if (suggestions.Count == 0)
        {
            Console.WriteLine("No suggestions found.");
            return;
        }

        int establishedCount = suggestions.Count(suggestion => suggestion.tier == Tier.Established);
        int recentCount = suggestions.Count(suggestion => suggestion.tier == Tier.Recent);
        decimal reclaimableBytes = suggestions.Sum(suggestion => (decimal)suggestion.FileEntry.SizeBytes);
        Console.WriteLine(
            $"{suggestions.Count:N0} suggestions ({establishedCount:N0} established, {recentCount:N0} recent), " +
            $"~{FormatSize(reclaimableBytes)} reclaimable");

        int number = 1;
        RenderSuggestionTier("Established", Tier.Established, suggestions, ref number);
        RenderSuggestionTier("Recent", Tier.Recent, suggestions, ref number);
    }

    private void RenderSuggestionTier(
        string title,
        Tier tier,
        IReadOnlyList<Suggestion> suggestions,
        ref int number)
    {
        Console.WriteLine(title);
        foreach (var suggestion in suggestions.Where(item => item.tier == tier))
        {
            Console.WriteLine(
                $"  {number}. {suggestion.confidence}  " +
                $"{FormatSize(suggestion.FileEntry.SizeBytes)}  {suggestion.FileEntry.Name}");
            foreach (var reason in suggestion.Reasons)
            {
                Console.WriteLine($"     - {reason.Text}");
            }
            number++;
        }
    }

    private string FormatSize(decimal sizeBytes)
    {
        if (sizeBytes < 1024) return $"{sizeBytes:F0} B";
        if (sizeBytes < 1024m * 1024m) return $"{sizeBytes / 1024m:F2} KB";
        if (sizeBytes < 1024m * 1024m * 1024m) return $"{sizeBytes / (1024m * 1024m):F2} MB";
        return $"{sizeBytes / (1024m * 1024m * 1024m):F2} GB";
    }

    public FileEntry? ReadUserChoice(IReadOnlyList<FileEntry> files)
    {
        if (files.Count == 0)
        {
            return null;
        }

        Console.WriteLine($"Choose file by number (1-{files.Count}, or 0 to cancel)");
        while (true)
        {
            string? userChoice = Console.ReadLine();
            if (userChoice is null)
            {
                return null;
            }

            if (int.TryParse(userChoice, out int result)
                && result >= 0
                && result <= files.Count)
            {
                return result == 0 ? null : files[result - 1];
            }

            Console.WriteLine($"Choose a number between 1 and {files.Count}, or 0 to cancel.");
        }
    }

    public bool AskForConfirmation(string question) => AskYesNo(question);

    public void WriteMessage(string message) => Console.WriteLine(message);

    public static bool AskYesNo(string question)
    {
        while (true)
        {
            Console.WriteLine($"{question} (y/n): ");
            string? input = Console.ReadLine()?.Trim().ToLower();

            switch (input)
            {
                case "y":
                case "yes":
                case "true":
                    return true;
                case "n":
                case "no":
                case "false":
                    return false;
                default:
                    Console.WriteLine("Please enter y or n");
                    break;
            }
        }
    }
}