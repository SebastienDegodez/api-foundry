using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="ITeamHoldings"/> answered by Team context's published <see cref="ITeamSpaceRepositoryOwners"/>
/// (§11 Isolation): the team spaces a repository is bound to, common when none, and the APIs assigned to one (A4.1).
/// </summary>
internal sealed class TeamRepositoryOwners(ITeamSpaceRepositoryOwners owners) : ITeamHoldings
{
    public ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken) => owners.OwnerOfAsync(repository, cancellationToken);

    public ValueTask<IReadOnlyDictionary<RepositoryName, ApiOwner>> OwnersOfAsync(IReadOnlyCollection<RepositoryName> repositories, CancellationToken cancellationToken) =>
        owners.OwnersOfAsync(repositories, cancellationToken);

    public ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken) => owners.AssignedAsync(cancellationToken);
}
