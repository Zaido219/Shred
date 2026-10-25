using Shred.Cli.Renderer;
using Shred.Core.Models;

namespace Shred.Core.Tests;

public class ConsoleRendererTests
{
    [Fact]
    public void Render_WhenNoFoldersAreProvided_WritesNothing()
    {
        var originalOutput = Console.Out;
        using var output = new StringWriter();

        try
        {
            Console.SetOut(output);

            var renderer = new ConsoleRenderer();
            renderer.Render(Array.Empty<IGrouping<string, FileEntry>>());

            Assert.Equal(string.Empty, output.ToString());
        }
        finally
        {
            Console.SetOut(originalOutput);
        }
    }
}
