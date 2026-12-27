using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The implementation of <see cref="IApisToTransfer"/> (A2.2): the APIs with a contract of the catalogue the last pass kept, each owned as the
/// repositories of the spaces, read now, and the assignments given tell; and those assigned that it holds no more, but the deleted ones. No entry point: Access calls it through the interface.
/// </summary>
internal sealed class CatalogueApisToTransfer(IKeptCatalogueGateway catalogue, IDeletedApis deletions, ITeamSpaceRepositoryOwners owners) : IApisToTransfer
{
    public async Task<SpaceHoldings> ReadAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken)
    {
        var kept = await catalogue.ReadAsync(cancellationToken) ?? throw new CatalogueNotReadYetException();
        var deleted = await deletions.DeletedAsync(cancellationToken);
        var privates = await catalogue.PrivateApisAsync(cancellationToken);
        var known = await owners.OwnersOfAsync([.. kept.ImportingRepositories()], cancellationToken);
        return (space, assigned) =>
        {
            var owned = kept.OwnedAs(repository => known[repository], assigned);
            var untold = owned.HiddenFrom(teams, privates).Union(teams.Contains(space) ? [] : owned.GonePrivate(privates)).ToHashSet();
            return owned.ToTransferFrom(space, [.. assigned.To(space).Where(api => !deleted.Contains(api))], repository => known[repository], untold);
        };
    }
}
