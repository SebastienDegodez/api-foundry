using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>Adapter of <see cref="ITeamApis"/>: the APIs the catalogue tells a team space owns (<see cref="ITeamSpaceApis"/>).</summary>
internal sealed class CatalogueTeamApis(ITeamSpaceApis apis) : ITeamApis
{
    public Task<IReadOnlyList<ApiName>> OwnedByAsync(TeamSpaceId teamSpace, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        apis.OwnedByAsync(teamSpace, teams, cancellationToken);
}
