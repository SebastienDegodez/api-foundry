namespace Foundry.Domain.Proposal;

/// <summary>
/// The state of an automatic merge and what it came to (E4.3): awaiting, merging, merged with its merge commit, or
/// stopped with its cause and the forge's words.
/// </summary>
public sealed record MergeStatus(MergeState State, MergeOutcome Outcome)
{
    internal static readonly MergeStatus Awaiting = new(MergeState.Awaiting, MergeOutcome.None);
    internal static readonly MergeStatus Merging = new(MergeState.Merging, MergeOutcome.None);

    internal static MergeStatus Merged(MergeCommit commit)
    {
        return new MergeStatus(MergeState.Merged, new MergeOutcome(null, commit.Value));
    }

    internal static MergeStatus Stopped(MergeStopCause cause, string words)
    {
        return new MergeStatus(MergeState.Stopped, new MergeOutcome(cause, words));
    }
}
