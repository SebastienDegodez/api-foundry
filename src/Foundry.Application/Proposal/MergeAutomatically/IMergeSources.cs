using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Proposal;

/// <summary>
/// What the rule of automatic merge reads, on each question, to keep a pull request from a merge (E4.3, E1.13, §11
/// Isolation): the team's rule, the owner of the base repository and whether the team space reaches it, and the rejection
/// filter, the checks and the writer of the delivery gate. Synchronous and read-only: it decides nothing, and
/// <see cref="MergeEligibility"/> keeps the decision.
/// </summary>
public interface IMergeSources
{
    bool AllowsMerge(TeamSpaceId teamSpace);

    ApiOwner OwnerOf(RepositoryName repository);

    bool Reaches(TeamSpaceId teamSpace, RepositoryName repository);

    IRejectionFilter Filter { get; }

    IDeliveryChecks Checks { get; }

    IPullRequestWriter Writer(TeamSpaceId teamSpace);
}
