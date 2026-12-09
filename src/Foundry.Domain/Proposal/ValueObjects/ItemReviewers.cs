using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// Who accepted each item of one proposal, as the decision journal kept it (E1.13, FR-104): for an item, the person of
/// its last acceptance. The team's rule and a pull request opening accept nothing here.
/// </summary>
public sealed class ItemReviewers
{
    private readonly ValueList<ProposalItemDecided> acceptances;

    private ItemReviewers(ValueList<ProposalItemDecided> acceptances)
    {
        this.acceptances = acceptances;
    }

    /// <summary>The acceptances by a person, among the decisions of a team space, of the items of this proposal.</summary>
    public static ItemReviewers Of(ProposalId proposal, IEnumerable<ProposalItemDecided> decisions)
    {
        return new ItemReviewers(decisions
            .Where(decided => decided.Item.ProposalId == proposal && decided.Ruling.Verdict.Decision == VerdictKind.Accepted)
            .ToValueList());
    }

    /// <summary>The person who last accepted this item; the team's rule when nobody did.</summary>
    internal Reviewer Of(ReviewItemKey key)
    {
        return acceptances.LastOrDefault(decided => decided.Item.Key == key)?.Ruling.Stamp.Reviewer ?? Reviewer.TeamRule;
    }
}
