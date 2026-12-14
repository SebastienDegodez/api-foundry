using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="SummarizeOpenProposalsQuery"/>: reads every proposal of the team space, never another's (P-I4), and
/// counts what the ones not yet approved still wait for, and how many of their values an AI set.
/// </summary>
public sealed class SummarizeOpenProposalsUseCase
{
    private readonly IProposalRepository proposals;
    private readonly IConfidenceThresholds thresholds;

    public SummarizeOpenProposalsUseCase(IProposalRepository proposals, IConfidenceThresholds thresholds)
    {
        this.proposals = proposals;
        this.thresholds = thresholds;
    }

    /// <summary>A use case that holds the scores against the default threshold, 0.80.</summary>
    public SummarizeOpenProposalsUseCase(IProposalRepository proposals)
        : this(proposals, IConfidenceThresholds.Unset)
    {
    }

    public async Task<OpenProposalsSummaryViewModel> HandleAsync(SummarizeOpenProposalsQuery query, CancellationToken cancellationToken)
    {
        var open = (await ReviewsInAsync(query.TeamSpaceId, cancellationToken)).Where(review => !review.Approved).ToList();
        var pending = open.Sum(review => review.PendingCount);
        var values = open.SelectMany(review => review.Items).SelectMany(item => item.Values).ToList();
        var aiValues = values.Count(value => OriginKinds.Of(value.Origin()).ByAi());
        return new OpenProposalsSummaryViewModel(open.Count, pending, values.Count, aiValues);
    }

    private async Task<List<ProposalReviewViewModel>> ReviewsInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        var threshold = await thresholds.OfAsync(teamSpaceId, cancellationToken);
        return (await proposals.AllInAsync(teamSpaceId, cancellationToken)).Select(proposal =>
        {
            ProposalReviewBuilder review = new(threshold);
            proposal.DescribeTo(review);
            return review.Build();
        }).ToList();
    }
}
