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

    [Fact]
    public void RenderSuggestions_PrintsOrderedTierSectionsAndReasons()
    {
        var suggestions = new[]
        {
            CreateSuggestion("established.tmp", Tier.Established, Confidence.High, "Temporary file"),
            CreateSuggestion("recent.tmp", Tier.Recent, Confidence.Medium, "Partial download")
        };
        var originalOutput = Console.Out;
        using var output = new StringWriter();

        try
        {
            Console.SetOut(output);
            new ConsoleRenderer().RenderSuggestions(suggestions);
        }
        finally
        {
            Console.SetOut(originalOutput);
        }

        string result = output.ToString();
        Assert.Contains("2 suggestions (1 established, 1 recent), ~2 B reclaimable", result);
        Assert.Contains("Established" + Environment.NewLine + "  1. High", result);
        Assert.Contains("     - Temporary file", result);
        Assert.Contains("Recent" + Environment.NewLine + "  2. Medium", result);
        Assert.Contains("     - Partial download", result);
    }

    [Fact]
    public void RenderSuggestions_WhenEmpty_PrintsNoSuggestionsMessage()
    {
        var originalOutput = Console.Out;
        using var output = new StringWriter();

        try
        {
            Console.SetOut(output);
            new ConsoleRenderer().RenderSuggestions(Array.Empty<Suggestion>());
        }
        finally
        {
            Console.SetOut(originalOutput);
        }

        Assert.Equal("No suggestions found." + Environment.NewLine, output.ToString());
    }

    [Fact]
    public void ReadUserChoice_InvalidNumberThenValidNumber_ReturnsSelectedFile()
    {
        var files = new[]
        {
            CreateSuggestion("first.tmp", Tier.Established, Confidence.High, "Temporary file").FileEntry,
            CreateSuggestion("second.tmp", Tier.Recent, Confidence.Medium, "Partial download").FileEntry
        };
        var originalInput = Console.In;
        using var input = new StringReader("9" + Environment.NewLine + "2" + Environment.NewLine);

        try
        {
            Console.SetIn(input);
            var selected = new ConsoleRenderer().ReadUserChoice(files);

            Assert.Same(files[1], selected);
        }
        finally
        {
            Console.SetIn(originalInput);
        }
    }

    [Fact]
    public void ReadUserChoice_ZeroCancelsSelection()
    {
        var files = new[]
        {
            CreateSuggestion("first.tmp", Tier.Established, Confidence.High, "Temporary file").FileEntry
        };
        var originalInput = Console.In;
        using var input = new StringReader("0" + Environment.NewLine);

        try
        {
            Console.SetIn(input);
            Assert.Null(new ConsoleRenderer().ReadUserChoice(files));
        }
        finally
        {
            Console.SetIn(originalInput);
        }
    }

    private static Suggestion CreateSuggestion(
        string name,
        Tier tier,
        Confidence confidence,
        string reason)
    {
        var file = new FileEntry(
            Path.Combine("test", name),
            name,
            Path.GetExtension(name),
            1,
            DateTime.UnixEpoch,
            DateTime.UnixEpoch,
            DateTime.UnixEpoch);

        return new Suggestion(file)
        {
            tier = tier,
            confidence = confidence,
            Reasons = [new Reason { RuleId = "test", Text = reason, Weight = 1 }]
        };
    }
}