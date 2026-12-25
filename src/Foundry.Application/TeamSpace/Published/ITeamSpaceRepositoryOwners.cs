using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of Team context's repository bindings (§11 Isolation, E4.3): the owner of a repository, the
/// team spaces an administrator bound it to, in the settings or by a decision, common when none. Read again on every call, never
/// kept; fails with <see cref="TeamRepositoriesUnreadableException"/> when it cannot be told. It also tells the APIs an administrator
/// assigned to a team space, which tell the owner of an API before its repositories do (A4.1, <see cref="AssignedApis.OwnerOf"/>): the two
/// are read together, so that no answer rests on one alone, and fail with <see cref="ApiAssignmentsUnreadableException"/> when the
/// assignments cannot be told.
/// Implemented by TeamSpaceRepositoryOwners of Team context.
/// </summary>
public interface ITeamSpaceRepositoryOwners
{
    /// <summary>Read without blocking.</summary>
    ValueTask<ApiOwner> OwnerOfAsync(RepositoryName? repository, CancellationToken cancellationToken);

    /// <summary>The owner of each of these repositories, told at one same moment by one reading of the bindings.</summary>
    ValueTask<IReadOnlyDictionary<RepositoryName, ApiOwner>> OwnersOfAsync(IReadOnlyCollection<RepositoryName> repositories, CancellationToken cancellationToken);

    /// <summary>The APIs assigned now, each to one team space alone.</summary>
    ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken);
}
