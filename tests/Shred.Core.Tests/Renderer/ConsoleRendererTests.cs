using Shred.Cli.Renderer;
using Shred.Core.Models;

namespace Shred.Core.Tests;

public class ConsoleRendererTests
{
    private static string RenderToString(
        IEnumerable<IGrouping<string, FileEntry>> folders,
        SortOptions sortOptions,
        int totalScannedFiles)
    {
        var originalOutput = Console.Out;
        using var output = new StringWriter();

        try
        {
            Console.SetOut(output);
            new ConsoleRenderer().Render(folders, sortOptions, totalScannedFiles);
            return output.ToString();
        }
        finally
        {
            Console.SetOut(originalOutput);
        }
    }

    [Fact]
    public void Render_WhenNoFoldersAreProvided_PrintsOnlyTheHeader()
    {
        var result = RenderToString(
            Array.Empty<IGrouping<string, FileEntry>>(),
            new SortOptions(SortKey.Touch, true, null),
            0);

        Assert.Equal(
            "Sorted by touch (desc), showing 0 files" + Environment.NewLine,
            result);
    }

    [Fact]
    public void Render_WhenTopIsSet_HeaderShowsTopAndTotal()
    {
        var result = RenderToString(
            Array.Empty<IGrouping<string, FileEntry>>(),
            new SortOptions(SortKey.Size, false, 20),
            50);

        Assert.Equal(
            "Sorted by size (asc), showing top 20 of 50 files" + Environment.NewLine,
            result);
    }
}