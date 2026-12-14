using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// What a use case reads of a proposal's delivery (E1.10, E1.13, E1.20, E1.21): what would leave now, the checks on it,
/// the export of the checked files, the description of the pull request, and the writer of its text in the team space's
/// language. Synchronous and read-only: nothing is saved, and the approval stays with <see cref="DeliveryGate"/>, which
/// takes the writer this port gives.
/// </summary>
public interface IDeliverySources
{
    PullRequestDescription Describe(DomainProposal proposal, TeamSpaceId teamSpace);

    DeliveryCandidate Candidate(DomainProposal proposal, TeamSpaceId teamSpace);

    CheckReport Check(DomainProposal proposal, TeamSpaceId teamSpace);

    DeliveryContent Export(DomainProposal proposal, TeamSpaceId teamSpace);

    IPullRequestWriter Writer(TeamSpaceId teamSpace);
}
