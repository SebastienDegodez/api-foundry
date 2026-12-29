using Foundry.Application.Catalogue.Published;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>Test design's port <see cref="IHiddenApis"/> answered by the catalogue's published query <see cref="ITeamSpaceApis"/>.</summary>
internal sealed class CatalogueHiddenApis(ITeamSpaceApis catalogue) : IHiddenApis
{
    public async Task<HiddenApis> HiddenFromAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        new(await catalogue.HiddenFromAsync(teams, cancellationToken));
}
