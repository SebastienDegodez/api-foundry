using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of Team context's repository bindings (§11 Isolation, E4.3): the owner of a repository, the
/// team spaces an administrator bound it to, common when none. Synchronous while the downstream ports it serves are.
/// Implemented by TeamSpaceRepositoryOwners of Team context.
/// </summary>
public interface ITeamSpaceRepositoryOwners
{
    /// <summary>The owner of this repository; common when there is none.</summary>
    ApiOwner OwnerOf(RepositoryName? repository);

    /// <summary>Async twin of <see cref="OwnerOf"/>.</summary>
    ValueTask<ApiOwner> OwnerOfAsync(RepositoryName? repository, CancellationToken cancellationToken);
}
