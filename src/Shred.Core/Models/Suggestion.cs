namespace Shred.Core.Models;

public sealed record Suggestion
{
    public FileEntry FileEntry;
    public IReadOnlyList<Reason> Reasons {get; init;} = [];
    public int TotalScore => Reasons.Sum(r => r.Weight);
    public Confidence confidence {get; set;}
    public Tier tier {get; set;}


    public Suggestion(FileEntry fileEntry)
    {
        FileEntry = fileEntry;
    }

}