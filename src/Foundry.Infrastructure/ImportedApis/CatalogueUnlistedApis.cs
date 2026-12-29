using Foundry.Application.Catalogue.Published;
using Foundry.Application.ImportedApis;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ImportedApis;

/// <summary>The listing's port <see cref="IUnlistedApis"/> answered by the catalogue's published query <see cref="ITeamSpaceApis"/>.</summary>
internal sealed class CatalogueUnlistedApis(ITeamSpaceApis catalogue) : IUnlistedApis
{
    public Task<IReadOnlySet<ApiName>> HiddenFromAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        catalogue.HiddenFromAsync(teams, cancellationToken);
}
