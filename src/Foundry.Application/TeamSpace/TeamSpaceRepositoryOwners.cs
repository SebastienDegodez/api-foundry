using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceRepositoryOwners"/>: who owns a repository, the team spaces the settings of the
/// instance bind it to or an administrator attached it to; common when it is bound to none or names no repository (§11 Isolation,
/// E4.3); and the APIs assigned to a team space (A4.1). No entry point: the downstream adapters of Test design, Proposal and the Catalogue call it through the interface.
/// </summary>
public sealed class TeamSpaceRepositoryOwners(IInstanceBindings bindings) : ITeamSpaceRepositoryOwners
{
    public async ValueTask<ApiOwner> OwnerOfAsync(RepositoryName? repository, CancellationToken cancellationToken) =>
        repository is null ? ApiOwner.Common() : (await bindings.OwnersAsync(cancellationToken)).OwnerOf(repository);

    public async ValueTask<IReadOnlyDictionary<RepositoryName, ApiOwner>> OwnersOfAsync(IReadOnlyCollection<RepositoryName> repositories, CancellationToken cancellationToken)
    {
        var owners = await bindings.OwnersAsync(cancellationToken);
        return repositories.Distinct().ToDictionary(repository => repository, owners.OwnerOf);
    }

    public async ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken) => (await bindings.OwnersAsync(cancellationToken)).Assigned;
}
