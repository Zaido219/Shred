using System.Globalization;
using Shred.Core.Models;

namespace Shred.App;

public sealed class FileRowViewModel
{
    public FileRowViewModel(FileEntry file)
    {
        ArgumentNullException.ThrowIfNull(file);

        Name = file.Name;
        Folder = file.ParentFolder;
        DisplaySize = FormatSize(file.SizeBytes);
        DisplayDate = file.ModifiedUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        GroupName = Folder;
    }

    public FileRowViewModel(Suggestion suggestion)
    {
        ArgumentNullException.ThrowIfNull(suggestion);
        ArgumentNullException.ThrowIfNull(suggestion.FileEntry);

        var file = suggestion.FileEntry;
        Name = file.Name;
        Folder = file.ParentFolder;
        DisplaySize = FormatSize(file.SizeBytes);
        DisplayDate = file.ModifiedUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Tier = suggestion.tier;
        Confidence = suggestion.confidence;
        DisplayConfidence = suggestion.confidence.ToString();
        Reasons = suggestion.Reasons.ToList();
        ReasonsText = string.Join(
            Environment.NewLine,
            suggestion.Reasons.Select(reason => $"\u2022 {reason.Text}"));
        GroupName = suggestion.tier.ToString();
    }

    public string Name { get; }
    public string Folder { get; }
    public string DisplaySize { get; }
    public string DisplayDate { get; }
    public string GroupName { get; }
    public Tier? Tier { get; }
    public Confidence? Confidence { get; }
    public string DisplayConfidence { get; } = string.Empty;
    public IReadOnlyList<Reason> Reasons { get; } = [];
    public string ReasonsText { get; } = string.Empty;
    public bool HasReasons => Reasons.Count > 0;

    private static string FormatSize(long sizeBytes)
    {
        if (sizeBytes < 1024)
            return $"{sizeBytes.ToString("F0", CultureInfo.InvariantCulture)} B";
        if (sizeBytes < 1024L * 1024L)
            return $"{(sizeBytes / 1024m).ToString("F2", CultureInfo.InvariantCulture)} KB";
        if (sizeBytes < 1024L * 1024L * 1024L)
            return $"{(sizeBytes / (1024m * 1024m)).ToString("F2", CultureInfo.InvariantCulture)} MB";
        return $"{(sizeBytes / (1024m * 1024m * 1024m)).ToString("F2", CultureInfo.InvariantCulture)} GB";
    }
}
