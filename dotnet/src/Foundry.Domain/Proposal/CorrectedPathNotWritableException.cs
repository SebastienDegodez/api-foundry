namespace Foundry.Domain.Proposal;

/// <summary>
/// Refusal of a correction whose path the item's example cannot follow (E5.1): through a value that holds no member,
/// or past the end of a list. Nothing changes, nothing is journaled.
/// </summary>
public sealed class CorrectedPathNotWritableException(string path) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "CorrectedPathNotWritable";

    public string Path { get; } = path;
}
