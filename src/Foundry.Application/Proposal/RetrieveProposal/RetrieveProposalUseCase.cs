using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RetrieveProposalQuery"/>: the proposal of the team space as a <see cref="ProposalReviewViewModel"/>,
/// its items scored and held against the team space's confidence threshold (E4.3, E4.6), with whether it allows
/// automatic acceptance, or <see cref="ProposalNotFoundException"/>: the proposal is found before the threshold is read,
/// so an unknown one is never mistaken for anything else.
/// </summary>
public sealed class RetrieveProposalUseCase
{
    private readonly IProposalRepository proposals;
    private readonly ITeamAcceptanceRules rules;

    public RetrieveProposalUseCase(IProposalRepository proposals, IConfidenceThresholds thresholds)
        : this(proposals, new ThresholdOnlyRules(thresholds))
    {
    }

    private RetrieveProposalUseCase(IProposalRepository proposals, ITeamAcceptanceRules rules)
    {
        this.proposals = proposals;
        this.rules = rules;
    }

    /// <summary>A reader for a caller that does not hold the scores against a team's own threshold: every team space has the default one, 0.80.</summary>
    public RetrieveProposalUseCase(IProposalRepository proposals)
        : this(proposals, IConfidenceThresholds.Unset)
    {
    }

    /// <summary>A use case that also tells whether the team space allows automatic acceptance (E4.3), with the threshold it relies on.</summary>
    public static RetrieveProposalUseCase WithAcceptance(IProposalRepository proposals, ITeamAcceptanceRules rules)
    {
        return new RetrieveProposalUseCase(proposals, rules);
    }

    public async Task<ProposalReviewViewModel> HandleAsync(RetrieveProposalQuery query, CancellationToken cancellationToken)
    {
        var proposal = await proposals.FindAsync(query.ProposalId, query.TeamSpaceId, cancellationToken)
            ?? throw new ProposalNotFoundException(query.ProposalId);
        ProposalReviewBuilder review = new(await rules.OfAsync(query.TeamSpaceId, cancellationToken));
        proposal.DescribeTo(review);
        return review.Build();
    }

    private sealed class ThresholdOnlyRules(IConfidenceThresholds thresholds) : ITeamAcceptanceRules
    {
        public AcceptanceSetting Of(TeamSpaceId teamSpaceId) =>
            new(false, thresholds.Of(teamSpaceId));

        public async ValueTask<AcceptanceSetting> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            new(false, await thresholds.OfAsync(teamSpaceId, cancellationToken));
    }
}
