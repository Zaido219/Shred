using Shred.Core.Models;
namespace Shred.Cli;

public interface IConsoleRenderer
{
    void Render(IEnumerable<IGrouping<string, FileEntry>> folders, SortOptions sortOptions, int TotalScannedFiles);
    void RenderSuggestions(IReadOnlyList<Suggestion> suggestions);
}