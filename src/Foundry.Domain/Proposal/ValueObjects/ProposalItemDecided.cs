namespace Foundry.Domain.Proposal;

public sealed record ProposalItemDecided(DecidedItem Item, Ruling Ruling)
{
    /// <summary>Whether a person accepted an item of this proposal.</summary>
    internal bool AcceptsAnItemOf(ProposalId proposal)
    {
        return Item.Of(proposal) && Ruling.Accepts();
    }

    /// <summary>Whether this decision journals the opening of a pull request of this proposal (E1.13): its reason is the pull request's address.</summary>
    public bool OpensThePullRequestOf(ProposalId proposal)
    {
        return Item.Of(proposal) && Ruling.Verdict.Decision == VerdictKind.PullRequestOpened;
    }

    /// <summary>Whether this decision journals that a person took this proposal back.</summary>
    public bool Discards(ProposalId proposal)
    {
        return Item.Of(proposal) && Ruling.Verdict.Decision == VerdictKind.ProposalDiscarded;
    }

    /// <summary>Whether this decision is about the item of this key.</summary>
    internal bool Decides(ReviewItemKey key)
    {
        return Item.Key == key;
    }

    /// <summary>Who decided, and when, as the acceptance of a delivered example.</summary>
    internal ExampleAcceptance Acceptance()
    {
        return new ExampleAcceptance(Ruling.Reviewer(), Ruling.Stamp.DecidedAt);
    }
}
