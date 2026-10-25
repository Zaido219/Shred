using Shred.Core.Models;
namespace Shred.Cli.Renderer;

public sealed class ConsoleRenderer : IConsoleRenderer
{
    public void Render(IEnumerable<IGrouping<string, FileEntry>> folders)
    {
        foreach (var folder in folders)
        {
            Console.WriteLine($"{folder.Key} ({folder.Count()} files)");

            foreach (var file in folder)
            {
                Console.WriteLine(
                  $"  {file.ModifiedUtc:yyyy-MM-dd}  {file.SizeBytes:N0} B  {file.Name}");
            }
        }
    }
}