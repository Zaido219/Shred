// It’s a small class in Shred.Core whose only job is to answer 
// “which folders should Shred scan by default?” Instead of the CLI hardcoding paths like 
// C:\Users\you\Desktop, it asks KnownFolders and gets back a list of paths. 
// That way the CLI and the future GUI share the same list.
namespace Shred.Core.Models;
public static class KnownFolders
{
    public static IReadOnlyList<string> GetDefaultRoots()
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        
        return new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
            Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
            Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
            Path.Combine(profile, "Downloads"),
        }
        .Where(p => !string.IsNullOrEmpty(p) && Directory.Exists(p))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToList();
    }
}