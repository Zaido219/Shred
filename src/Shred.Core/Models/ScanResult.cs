namespace Shred.Core.Models;
public class ScanResult
{
    public FileEntry[]? Entries; // this are the found files
    public SkippedFile[]? SkippedFiles;
    public int SkippedCount => SkippedFiles.Length; 

}

public class SkippedFile
{
    public string FilePath = string.Empty;
    public string SkippedReason = string.Empty;
}