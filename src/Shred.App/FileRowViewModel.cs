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
    }

    public string Name { get; }
    public string Folder { get; }
    public string DisplaySize { get; }
    public string DisplayDate { get; }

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
