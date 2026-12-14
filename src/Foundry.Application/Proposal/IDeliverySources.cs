using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// What a use case reads to decide a proposal's delivery (E1.10, E1.13, E1.20, E1.21): the rejection filter and the
/// checks the gate runs, the pull request writer of a team space (in its language), and the description of the pull
/// request. Read-only: nothing is saved, and the decision stays with <see cref="DeliveryGate"/>. The writer and the
/// description read the team space's language, so they are awaited (a <see cref="CancellationToken"/> last).
/// </summary>
public interface IDeliverySources
{
    IRejectionFilter Filter { get; }

    /// <summary>The pull request writer of the team space: its language is read first.</summary>
    ValueTask<IPullRequestWriter> WriterAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken);

    /// <summary>The report of the checks of E1.10 on that candidate.</summary>
    ValueTask<CheckReport> CheckAsync(DeliveryCandidate candidate, CancellationToken cancellationToken);

    /// <summary>The description of the pull request of that proposal, in the language of the team space.</summary>
    ValueTask<PullRequestDescription> DescribeAsync(DomainProposal proposal, TeamSpaceId teamSpace, CancellationToken cancellationToken);
}
