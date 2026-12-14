using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// What a use case reads to decide a proposal's delivery (E1.10, E1.13, E1.20, E1.21): the rejection filter and the
/// checks the gate runs, the pull request writer of a team space (in its language), and the description of the pull
/// request. Read-only: nothing is saved, and the decision stays with <see cref="DeliveryGate"/>. The writer and the
/// description read the team space's language, so they have an async twin (a <see cref="CancellationToken"/> last) that
/// reads it awaited; the synchronous members stay for the callers that are synchronous.
/// </summary>
public interface IDeliverySources
{
    IRejectionFilter Filter { get; }

    IDeliveryChecks Checks { get; }

    IPullRequestWriter Writer(TeamSpaceId teamSpace);

    PullRequestDescription Describe(DomainProposal proposal, TeamSpaceId teamSpace);

    /// <summary>The async twin of <see cref="Writer"/>: the language of the team space is read first, awaited.</summary>
    ValueTask<IPullRequestWriter> WriterAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken);

    /// <summary>The async twin of <c>Checks.Check</c>: the report of the checks of E1.10 on that candidate, awaited.</summary>
    ValueTask<CheckReport> CheckAsync(DeliveryCandidate candidate, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Describe"/>.</summary>
    ValueTask<PullRequestDescription> DescribeAsync(DomainProposal proposal, TeamSpaceId teamSpace, CancellationToken cancellationToken);
}
