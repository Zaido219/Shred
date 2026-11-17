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
    private string FormatSize(long sizeBytes)
    {
        if (sizeBytes < 1024) return $"{sizeBytes} B";
        if (sizeBytes < 1024 * 1024) return $"{sizeBytes / 1024.0:F2} KB";
        if (sizeBytes < 1024 * 1024 * 1024) return $"{sizeBytes / (1024.0 * 1024):F2} MB";
        return $"{sizeBytes / (1024.0 * 1024 * 1024):F2} GB";
    }

    public FileEntry? ReadUserChoice(IReadOnlyList<FileEntry> files)
    {
        // todo: handle empty list
        // todo: handle out-of-range selection
        int fileCount = files.Count;
        Console.WriteLine("Choose file by number");
        while (true)
        {
            string userChoice = Console.ReadLine() ?? string.Empty;

            if (int.TryParse(userChoice, out int result))
            {
                // selected file is at selected number - 1
                return files[result - 1];
            }
            else
            {
                Console.WriteLine("Out of range");
            }
        }
    }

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