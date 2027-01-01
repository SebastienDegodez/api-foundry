namespace Foundry.Domain.Proposal;

/// <summary>
/// What the journal records a person did on an item (E1.13, E5.1), apart from the item's own <see cref="Decision"/>:
/// an acceptance or a rejection decides the item, a correction sends it back to pending (P-I8). The team's explicit
/// rule accepts an item automatically, and a person cancels that acceptance, which sends the item back to pending
/// (E4.3). The team's rule of automatic merge merges the pull request of an item, or stops trying: neither changes
/// its decision (E4.3, E1.13). A person opens the pull request delivering an item, which changes no decision either
/// (E1.5, E1.13). A person takes the whole proposal back: its items are decided no more.
/// </summary>
public enum VerdictKind
{
    Accepted,
    Rejected,
    Corrected,
    AutomaticallyAccepted,
    AcceptanceCancelled,
    AutomaticallyMerged,
    AutomaticMergeStopped,
    PullRequestOpened,
    ProposalDiscarded,
}

/// <summary>What a <see cref="VerdictKind"/> does to the item it rules on.</summary>
public static class VerdictKinds
{
    /// <summary>The decision the item takes on this verdict.</summary>
    public static Decision ItemDecision(this VerdictKind kind) => kind switch
    {
        VerdictKind.Accepted => Decision.Accepted,
        VerdictKind.Rejected => Decision.Rejected,
        VerdictKind.Corrected => Decision.Pending,
        VerdictKind.AutomaticallyAccepted => Decision.AutomaticallyAccepted,
        VerdictKind.AcceptanceCancelled => Decision.Pending,
        VerdictKind.AutomaticallyMerged => Decision.AutomaticallyAccepted,
        VerdictKind.AutomaticMergeStopped => Decision.AutomaticallyAccepted,
        VerdictKind.PullRequestOpened => Decision.Accepted,
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
}
