using Shred.App.Services; 

public sealed class FileScannerServiceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "shred-tests", Guid.NewGuid().ToString("N"));

    public FileScannerServiceTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Scan_ReturnsFilesWithMetadata()
    {
        File.WriteAllText(Path.Combine(_root, "a.txt"), "hello");

        var results = new FileScannerService().Scan(_root).ToList();

        Assert.Single(results);
        Assert.Equal(5, results[0].FileSizeBytes);
        Assert.Equal(".txt", results[0].Extension);
    }
}