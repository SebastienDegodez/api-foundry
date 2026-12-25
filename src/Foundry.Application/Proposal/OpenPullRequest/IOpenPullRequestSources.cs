using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: what opening the pull request of a proposal reads before the forge is reached (E1.5, E1.10, §11 Isolation), each
/// read answered by its own source: the repositories a team space's settings name and the ones an administrator bound to
/// it, the owner of a repository, the APIs assigned, the rejection filter, the pull request writer of the team space and the checks of the
/// delivery. Read-only: the decisions stay with <see cref="OpenPullRequestUseCase"/> and the domain; the adapter only reads
/// and forwards.
/// </summary>
public interface IOpenPullRequestSources
{
    /// <summary>The repositories the team space's settings name.</summary>
    ValueTask<AllowedRepositories> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The repositories an administrator bound to the team space.</summary>
    ValueTask<BoundRepositories> BoundToAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The owner of that repository: the team spaces bound to it, common when none.</summary>
    ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken);

    /// <summary>The APIs an administrator assigned to a team space, which alone delivers them (A4.1).</summary>
    ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken);

    /// <summary>The filter of the items a person rejected.</summary>
    IRejectionFilter Filter { get; }

    /// <summary>The pull request writer of the team space: its language is read first.</summary>
    ValueTask<IPullRequestWriter> WriterAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken);

    /// <summary>The report of the checks of E1.10 on that candidate.</summary>
    ValueTask<CheckReport> CheckAsync(DeliveryCandidate candidate, CancellationToken cancellationToken);
}
