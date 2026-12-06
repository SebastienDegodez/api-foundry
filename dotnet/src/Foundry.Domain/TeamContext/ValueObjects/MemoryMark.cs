namespace Foundry.Domain.TeamContext;

/// <summary>
/// What a person said of a learned value, and where (E4.2): confirmed by a correction in a proposal, which it names, or
/// discarded for good, in no proposal. A value counts one confirmation per proposal it was corrected in.
/// </summary>
public sealed record MemoryMark
{
    public MemoryMark(MemoryVerdict verdict, string? proposal)
    {
        Verdict = verdict;
        Proposal = proposal ?? "";
    }

    /// <summary>Confirmed or discarded.</summary>
    public MemoryVerdict Verdict { get; }

    /// <summary>The proposal a confirmation was made in; empty for a discard.</summary>
    public string Proposal { get; }
}
