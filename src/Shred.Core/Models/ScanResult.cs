namespace Shred.Core.Models;
public class ScanResult
{
    public List<FileEntry> Entries { get; set; } = new();
    public List<SkippedFile> SkippedFiles { get; set; } = new();
    public int SkippedCount => SkippedFiles.Count;

}

public class SkippedFile
{
    public string FilePath = string.Empty;
    public string SkippedReason = string.Empty;
}