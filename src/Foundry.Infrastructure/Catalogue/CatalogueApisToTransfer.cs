using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The implementation of <see cref="IApisToTransfer"/> (A2.2): the APIs with a contract of the catalogue the last pass kept, each owned as the
/// repositories of the spaces, read now, and the assignments given tell. No entry point: Access calls it through the interface.
/// </summary>
internal sealed class CatalogueApisToTransfer(IKeptCatalogueGateway catalogue, ITeamSpaceRepositoryOwners owners) : IApisToTransfer
{
    public async Task<SpaceHoldings> ReadAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken)
    {
        if (await catalogue.ReadAsync(cancellationToken) is not { } kept)
        {
            return (_, _) => new ApisToTransfer([], 0);
        }

        var privates = await catalogue.PrivateApisAsync(cancellationToken);
        var known = await owners.OwnersOfAsync([.. kept.ImportingRepositories()], cancellationToken);
        return (space, assigned) =>
        {
            var owned = kept.OwnedAs(repository => known[repository], assigned);
            return owned.ToTransferFrom(space, repository => known[repository], owned.HiddenFrom(teams, privates));
        };
    }
}
