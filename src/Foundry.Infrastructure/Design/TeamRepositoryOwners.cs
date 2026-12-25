using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="IRepositoryOwners"/> answered by Team context's published <see cref="ITeamSpaceRepositoryOwners"/>
/// (§11 Isolation): the team spaces a repository is bound to, common when none.
/// </summary>
internal sealed class TeamRepositoryOwners(ITeamSpaceRepositoryOwners owners) : IRepositoryOwners
{
    public ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken) => owners.OwnerOfAsync(repository, cancellationToken);

    public ValueTask<IReadOnlyDictionary<RepositoryName, ApiOwner>> OwnersOfAsync(IReadOnlyCollection<RepositoryName> repositories, CancellationToken cancellationToken) =>
        owners.OwnersOfAsync(repositories, cancellationToken);
}
