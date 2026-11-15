using Shred.Core.DeletionHandler;
using Shred.Core.Models;

namespace Shred.Core.Tests;

public class DeletionServiceTests
{
    [Fact]
    public void SoftDelete_WhenMoveSucceeds_ReturnsUtcMoveTime()
    {
        var recycleBin = new FakeRecycleBin(true, null);
        var service = new DeletionService(recycleBin);
        var file = CreateFileEntry(@"C:\temp\sample.txt");

        var result = service.SoftDelete(file);

        Assert.Equal(file.Path, recycleBin.ReceivedPath);
        Assert.Equal(file.Path, result.OriginalPath);
        Assert.Equal(RecycleBinMoveStatus.MovedToRecycleBin, result.Status);
        Assert.NotNull(result.MovedAtUtc);
        Assert.Null(result.FailureReason);
    }

    [Fact]
    public void SoftDelete_WhenMoveFails_ReturnsFailureWithoutMoveTime()
    {
        const string failureReason = "The file could not be moved.";
        var recycleBin = new FakeRecycleBin(false, failureReason);
        var service = new DeletionService(recycleBin);
        var file = CreateFileEntry(@"C:\temp\sample.txt");

        var result = service.SoftDelete(file);

        Assert.Equal(file.Path, result.OriginalPath);
        Assert.Equal(RecycleBinMoveStatus.Failed, result.Status);
        Assert.Null(result.MovedAtUtc);
        Assert.Equal(failureReason, result.FailureReason);
    }

    private static FileEntry CreateFileEntry(string path) => new(
        path,
        Path.GetFileName(path),
        Path.GetExtension(path),
        0,
        DateTime.UnixEpoch,
        DateTime.UnixEpoch,
        DateTime.UnixEpoch);

    private sealed class FakeRecycleBin(bool moveSucceeded, string? failureReason) : IRecycleBin
    {
        public string? ReceivedPath { get; private set; }

        public bool TryMoveToRecycleBin(string path, out string? returnedFailureReason)
        {
            ReceivedPath = path;
            returnedFailureReason = failureReason;
            return moveSucceeded;
        }
    }
}
