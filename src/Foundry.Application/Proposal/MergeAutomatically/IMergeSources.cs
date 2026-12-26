using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Proposal;

/// <summary>
/// What the rule of automatic merge reads, on each question, to keep a pull request from a merge (E4.3, E1.13, §11
/// Isolation): how long the instance lets a merge await its forge, the team's rule, the owner of the base repository, the APIs assigned, those no team owns, and whether the team space reaches it, and the rejection
/// filter, the checks and the writer of the delivery gate. Read-only: it decides nothing, and
/// <see cref="MergeEligibility"/> keeps the decision. The reads that reach a team folder or a forge are awaited
/// (a <see cref="CancellationToken"/> last).
/// </summary>
public interface IMergeSources
{
    /// <summary>How long a merge awaits the forge before it is given up.</summary>
    TimeSpan MaximumAge { get; }

    IRejectionFilter Filter { get; }

    /// <summary>Whether the team space's rule allows the automatic merge.</summary>
    ValueTask<bool> AllowsMergeAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken);

    /// <summary>The owner of that repository: the team spaces bound to it, common when none.</summary>
    ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken);

    /// <summary>The APIs an administrator assigned to a team space, which alone delivers them (A4.1).</summary>
    ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken);

    /// <summary>The APIs no team owns now, as the catalogue shows them: nobody delivers one (A4.2).</summary>
    Task<IReadOnlySet<ApiName>> UnownedAsync(CancellationToken cancellationToken);

    /// <summary>Whether that team space reaches that repository.</summary>
    ValueTask<bool> ReachesAsync(TeamSpaceId teamSpace, RepositoryName repository, CancellationToken cancellationToken);

    /// <summary>The pull request writer of the team space.</summary>
    ValueTask<IPullRequestWriter> WriterAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken);

    /// <summary>The report of the checks of E1.10 on that candidate.</summary>
    ValueTask<CheckReport> CheckAsync(DeliveryCandidate candidate, CancellationToken cancellationToken);
}
