namespace Shred.Core.DeletionHandler;

public readonly record struct RecycleBinMoveResult(
    string OriginalPath,
    RecycleBinMoveStatus Status,
    DateTime? MovedAtUtc,
    string? FailureReason = null);