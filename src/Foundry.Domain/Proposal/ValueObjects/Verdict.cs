namespace Foundry.Domain.Proposal;

/// <summary>
/// What a person decides on an item, and why (E1.13, E5.1): an acceptance, a rejection or a correction, never a
/// pending state.
/// </summary>
public sealed record Verdict(VerdictKind Decision, DecisionReason Reason)
{
    public static Verdict Accepted()
    {
        return new Verdict(VerdictKind.Accepted, DecisionReason.None());
    }

    public static Verdict Corrected(DecisionReason reason)
    {
        return new Verdict(VerdictKind.Corrected, reason);
    }

    public static Verdict AutomaticallyAccepted(DecisionReason reason)
    {
        return new Verdict(VerdictKind.AutomaticallyAccepted, reason);
    }

    public static Verdict AcceptanceCancelled(DecisionReason reason)
    {
        return new Verdict(VerdictKind.AcceptanceCancelled, reason);
    }

    public static Verdict AutomaticallyMerged(DecisionReason reason)
    {
        return new Verdict(VerdictKind.AutomaticallyMerged, reason);
    }

    public static Verdict AutomaticMergeStopped(DecisionReason reason)
    {
        return new Verdict(VerdictKind.AutomaticMergeStopped, reason);
    }

    public static Verdict PullRequestOpened(DecisionReason address)
    {
        return new Verdict(VerdictKind.PullRequestOpened, address);
    }

    public static Verdict ProposalDiscarded()
    {
        return new Verdict(VerdictKind.ProposalDiscarded, DecisionReason.None());
    }

    public static Verdict Rejected(DecisionReason reason)
    {
        return new Verdict(VerdictKind.Rejected, reason);
    }
}
