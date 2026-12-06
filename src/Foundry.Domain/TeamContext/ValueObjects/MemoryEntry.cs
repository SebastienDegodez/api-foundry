namespace Foundry.Domain.TeamContext;

/// <summary>
/// One entry of a team space's memory (E4.2): a learned value and its mark, <c>LearnedValueConfirmed</c> in a proposal or
/// <c>LearnedValueDiscarded</c> as the journal keeps them.
/// </summary>
public sealed record MemoryEntry(LearnedValue Value, MemoryMark Mark)
{
    /// <summary>A correction to this value in this proposal: one more confirmation, unless the proposal already confirmed it.</summary>
    public static MemoryEntry Confirmed(LearnedValue value, string? proposal) => new(value, new MemoryMark(MemoryVerdict.Confirmed, proposal));

    /// <summary>This value discarded for good.</summary>
    public static MemoryEntry Discarded(LearnedValue value) => new(value, new MemoryMark(MemoryVerdict.Discarded, ""));

    /// <summary>Confirmed or discarded.</summary>
    public MemoryVerdict Verdict => Mark.Verdict;

    /// <summary>The proposal a confirmation was made in; empty for a discard.</summary>
    public string Proposal => Mark.Proposal;

    internal bool Is(MemoryVerdict expected) => Mark.Verdict == expected;
}
