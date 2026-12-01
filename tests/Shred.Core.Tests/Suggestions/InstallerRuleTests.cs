using Shred.Core.Models;
using Shred.Core.Suggestions;

namespace Shred.Core.Tests;

public class InstallerRuleTests
{
    [Theory]
    [InlineData("setup.exe")]
    [InlineData("package.msi")]
    [InlineData("image.iso")]
    [InlineData("setup.EXE")]
    public void Evaluate_ReturnsReasonForInstallerAndImageExtensions(string name)
    {
        var reason = new InstallerRule().Evaluate(CreateEntry(name));

        Assert.NotNull(reason);
        Assert.Equal("installer", reason.RuleId);
        Assert.Equal(2, reason.Weight);
    }

    [Theory]
    [InlineData("setup.ex")]
    [InlineData("package.ms")]
    [InlineData("image.is")]
    [InlineData("setup.exe.bak")]
    [InlineData("document.txt")]
    public void Evaluate_ReturnsNullForNearMissAndOrdinaryExtensions(string name)
    {
        Assert.Null(new InstallerRule().Evaluate(CreateEntry(name)));
    }

    private static FileEntry CreateEntry(string name)
    {
        var timestamp = DateTime.UnixEpoch;
        return new FileEntry(
            Path.Combine("test", name),
            name,
            Path.GetExtension(name),
            1,
            timestamp,
            timestamp,
            timestamp);
    }
}
