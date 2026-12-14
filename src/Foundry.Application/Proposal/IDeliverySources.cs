using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// What a use case reads to decide a proposal's delivery (E1.10, E1.13, E1.20, E1.21): the rejection filter and the
/// checks the gate runs, the pull request writer of a team space (in its language), and the description of the pull
/// request. Synchronous and read-only: nothing is saved, and the decision stays with <see cref="DeliveryGate"/>.
/// </summary>
public interface IDeliverySources
{
    IRejectionFilter Filter { get; }

    IDeliveryChecks Checks { get; }

    IPullRequestWriter Writer(TeamSpaceId teamSpace);

    PullRequestDescription Describe(DomainProposal proposal, TeamSpaceId teamSpace);
}
