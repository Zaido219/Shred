namespace Shred.Core.Models;
/// <summary>
/// One rule's explanation of why a file looks safe to delete.
/// A rule that matches a file returns one Reason. A Suggestion collects
/// all the Reasons for that file.
///
/// RuleId: stable machine name of the rule (e.g. "stale"), used by tests and logs.
/// Text:   the sentence shown to the user (e.g. "Not touched in 412 days").
/// Weight: points this rule adds to the file's total score, which becomes
///         its Low/Medium/High confidence.
///
/// Why it exists: Shred never suggests a file without saying why. A file
/// with no Reasons is never suggested, and the user sees every Reason
/// before confirming a deletion.
/// </summary>

//todo: if it's only liek this why make it a class?
// perhaps a simple record will do instead
public sealed class Reason
{
    public required string RuleId {get; set;}
    public required string Text {get; set;}
    public required int Weight;
}