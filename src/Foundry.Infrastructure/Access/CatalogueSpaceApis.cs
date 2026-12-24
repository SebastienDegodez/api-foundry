using Foundry.Application.Access;
using Foundry.Application.Catalogue.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Access;

/// <summary>The port <see cref="ISpaceApis"/> of the rights on single APIs answered by the catalogue's published query <see cref="ITeamSpaceApis"/>.</summary>
internal sealed class CatalogueSpaceApis(ITeamSpaceApis catalogue) : ISpaceApis
{
    public Task<IReadOnlyList<ApiName>> OwnedByAsync(TeamSpaceId space, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        catalogue.OwnedByAsync(space, teams, cancellationToken);

    public Task<IReadOnlySet<ApiName>> HiddenFromAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        catalogue.HiddenFromAsync(teams, cancellationToken);
}
