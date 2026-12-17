using Shred.Core.Models;

namespace Shred.Core.Services;

public sealed record FileListResult(
    IReadOnlyList<IGrouping<string, FileEntry>> Folders,
    IReadOnlyList<FileEntry> DisplayedFiles);
