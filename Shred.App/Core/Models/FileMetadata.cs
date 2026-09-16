using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shred.App.Core.Models
{
    internal class FileMetadata
    {
        internal string FilePath { get; init; } = string.Empty;
        internal long FileSizeBytes { get; init; }
        internal DateTime CreationTime { get; init; }
        internal DateTime LastAccessTime { get; init; }
        internal string Extension { get; init; } = string.Empty;
        internal bool HasZoneIdentifier { get; init; }
    }
}
