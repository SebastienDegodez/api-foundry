using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Proposal;

/// <summary>
/// What the rule of automatic merge reads, on each question, to keep a pull request from a merge (E4.3, E1.13, §11
/// Isolation): the team's rule, the owner of the base repository and whether the team space reaches it, and the rejection
/// filter, the checks and the writer of the delivery gate. Read-only: it decides nothing, and
/// <see cref="MergeEligibility"/> keeps the decision. The reads that reach a team folder or a forge have an async twin
/// (a <see cref="CancellationToken"/> last); the synchronous members stay for the callers that are synchronous.
/// </summary>
public interface IMergeSources
{
    bool AllowsMerge(TeamSpaceId teamSpace);

    ApiOwner OwnerOf(RepositoryName repository);

    bool Reaches(TeamSpaceId teamSpace, RepositoryName repository);

    IRejectionFilter Filter { get; }

    IDeliveryChecks Checks { get; }

    IPullRequestWriter Writer(TeamSpaceId teamSpace);

    /// <summary>The async twin of <see cref="AllowsMerge"/>.</summary>
    ValueTask<bool> AllowsMergeAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="OwnerOf"/>.</summary>
    ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Reaches"/>.</summary>
    ValueTask<bool> ReachesAsync(TeamSpaceId teamSpace, RepositoryName repository, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Writer"/>.</summary>
    ValueTask<IPullRequestWriter> WriterAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken);

    /// <summary>The async twin of <c>Checks.Check</c>: the report of the checks of E1.10 on that candidate.</summary>
    ValueTask<CheckReport> CheckAsync(DeliveryCandidate candidate, CancellationToken cancellationToken);
}
