using Shred.Cli;
using Shred.Core.Models;

namespace Shred.Core.Tests;

public class CommandLineParserTests
{
    [Fact]
    public void TryParse_ValidOptionCombination_ReturnsParsedOptions()
    {
        var result = CommandLineParser.TryParse(
            [@"C:\files", "--sort", "size", "--desc", "--top", "20", "--verbose", "--dry-run"],
            out var options,
            out var error);

        Assert.True(result);
        Assert.Null(error);
        Assert.Equal(
            new CommandLineOptions(@"C:\files", true, true, SortKey.Size, 20, true, false),
            options);
    }

    [Fact]
    public void TryParse_ValidOptionsInDifferentOrder_ReturnsParsedOptions()
    {
        var result = CommandLineParser.TryParse(
            ["--verbose", "--top", "3", @"C:\files", "--sort", "created"],
            out var options,
            out var error);

        Assert.True(result);
        Assert.Null(error);
        Assert.Equal(
            new CommandLineOptions(@"C:\files", true, false, SortKey.Created, 3, false, false),
            options);
    }

    [Theory]
    [InlineData("low", Confidence.Low)]
    [InlineData("medium", Confidence.Medium)]
    [InlineData("high", Confidence.High)]
    public void TryParse_SuggestOptions_SetsConfidence(string value, Confidence confidence)
    {
        var result = CommandLineParser.TryParse(
            ["--suggest", "--min-confidence", value, "--top", "2"],
            out var options,
            out var error);

        Assert.True(result);
        Assert.Null(error);
        Assert.Equal(2, options!.Top);
        Assert.True(options.IsSuggest);
        Assert.Equal(confidence, options.MinimumConfidence);
    }

    [Fact]
    public void TryParse_SuggestWithoutConfidence_UsesMediumByDefault()
    {
        var result = CommandLineParser.TryParse(
            ["--suggest"],
            out var options,
            out var error);

        Assert.True(result);
        Assert.Null(error);
        Assert.True(options!.IsSuggest);
        Assert.Equal(Confidence.Medium, options.MinimumConfidence);
    }

    [Fact]
    public void TryParse_MinimumConfidenceWithoutSuggest_ReturnsError()
    {
        var result = CommandLineParser.TryParse(
            ["--min-confidence", "high"],
            out var options,
            out var error);

        Assert.False(result);
        Assert.Null(options);
        Assert.Equal("--min-confidence can only be used with --suggest.", error);
    }

    [Theory]
    [InlineData("very-high")]
    [InlineData("LOW-ish")]
    public void TryParse_InvalidMinimumConfidence_ReturnsError(string value)
    {
        var result = CommandLineParser.TryParse(
            ["--suggest", "--min-confidence", value],
            out var options,
            out var error);

        Assert.False(result);
        Assert.Null(options);
        Assert.Equal("--min-confidence needs one of: low, medium, high.", error);
    }

    [Fact]
    public void TryParse_MissingMinimumConfidence_ReturnsError()
    {
        var result = CommandLineParser.TryParse(
            ["--suggest", "--min-confidence"],
            out var options,
            out var error);

        Assert.False(result);
        Assert.Null(options);
        Assert.Equal("--min-confidence needs one of: low, medium, high.", error);
    }

    [Theory]
    [InlineData("--sort", "size")]
    [InlineData("--desc", null)]
    public void TryParse_SuggestWithSortOption_ReturnsError(string option, string? value)
    {
        string[] args = value is null
            ? ["--suggest", option]
            : ["--suggest", option, value];

        var result = CommandLineParser.TryParse(args, out var options, out var error);

        Assert.False(result);
        Assert.Null(options);
        Assert.Equal("--suggest cannot be used with --sort or --desc.", error);
    }

    [Theory]
    [InlineData("--delete", false, true)]
    [InlineData("--dry-run", true, false)]
    public void TryParse_SuggestWithDeletionOption_IsValid(
        string option,
        bool isDryRun,
        bool isDelete)
    {
        var result = CommandLineParser.TryParse(
            ["--suggest", option],
            out var options,
            out var error);

        Assert.True(result);
        Assert.Null(error);
        Assert.True(options!.IsSuggest);
        Assert.Equal(isDryRun, options.IsDryRun);
        Assert.Equal(isDelete, options.IsDelete);
    }

    [Fact]
    public void TryParse_DeleteOption_SetsDeleteFlag()
    {
        var result = CommandLineParser.TryParse(
            [@"C:\files", "--delete"],
            out var options,
            out var error);

        Assert.True(result);
        Assert.Null(error);
        Assert.Equal(
            new CommandLineOptions(@"C:\files", false, false, null, null, false, true),
            options);
    }

    [Theory]
    [InlineData("--delete", "--dry-run")]
    [InlineData("--dry-run", "--delete")]
    public void TryParse_DeleteAndDryRunOptions_ReturnsError(string firstOption, string secondOption)
    {
        var result = CommandLineParser.TryParse(
            [firstOption, secondOption],
            out var options,
            out var error);

        Assert.False(result);
        Assert.Null(options);
        Assert.Equal("--delete and --dry-run cannot be used together", error);
    }

    [Fact]
    public void TryParse_UnknownSortKey_ReturnsError()
    {
        var result = CommandLineParser.TryParse(
            ["--sort", "unknown"],
            out var options,
            out var error);

        Assert.False(result);
        Assert.Null(options);
        Assert.Equal("--sort needs one of: touch, size, type, created.", error);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("abc")]
    public void TryParse_InvalidTopValue_ReturnsError(string value)
    {
        var result = CommandLineParser.TryParse(
            ["--top", value],
            out var options,
            out var error);

        Assert.False(result);
        Assert.Null(options);
        Assert.Equal("--top needs a positive whole number.", error);
    }
}
