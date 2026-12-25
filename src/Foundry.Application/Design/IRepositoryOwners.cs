using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the owner of a repository, the team spaces an administrator bound it to, common when none (§11 Isolation).
/// Test design reads no binding itself: the composition root answers it through Team context's published
/// <c>ITeamSpaceRepositoryOwners</c>.
/// </summary>
public interface IRepositoryOwners
{
    /// <summary>The owner of that repository.</summary>
    ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken);

    /// <summary>The owner of each of these repositories, told at one same moment by one reading of the bindings.</summary>
    ValueTask<IReadOnlyDictionary<RepositoryName, ApiOwner>> OwnersOfAsync(IReadOnlyCollection<RepositoryName> repositories, CancellationToken cancellationToken);
}
