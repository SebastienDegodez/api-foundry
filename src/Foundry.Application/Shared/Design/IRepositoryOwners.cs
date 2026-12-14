using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Port: the owner of a repository, the team spaces an administrator bound it to, common when none (§11 Isolation).
/// Test design reads no binding itself: the composition root answers it through Team context's published
/// <c>ITeamSpaceRepositoryOwners</c>.
/// </summary>
public interface IRepositoryOwners
{
    ApiOwner OwnerOf(RepositoryName repository);

    /// <summary>The async twin of <see cref="OwnerOf"/>.</summary>
    ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken);
}
