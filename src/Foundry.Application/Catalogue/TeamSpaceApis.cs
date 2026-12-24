using Foundry.Application.Catalogue.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The implementation of <see cref="ITeamSpaceApis"/>: the APIs the team space owns (<c>InternalCatalogue.ApisOf</c>) in the
/// catalogue as a person of these teams sees it. No entry point: the downstream adapters call it through the interface.
/// </summary>
public sealed class TeamSpaceApis(IKeptCatalogueGateway catalogue) : ITeamSpaceApis
{
    public async Task<IReadOnlyList<ApiName>> OwnedByAsync(TeamSpaceId space, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        (await SeenCatalogue.ReadAsync(catalogue, teams, cancellationToken))?.ApisOf(space) ?? [];

    public async Task<IReadOnlySet<ApiName>> HiddenFromAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        (await catalogue.ReadAsync(cancellationToken))?.HiddenFrom(teams, await catalogue.PrivateApisAsync(cancellationToken)) ?? new HashSet<ApiName>();
}
