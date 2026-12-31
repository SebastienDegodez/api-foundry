using Foundry.Application.Catalogue.Published;
using Foundry.Domain.Catalogue;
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

    public Task<IReadOnlySet<ApiName>> HiddenFromAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        PrivateToOthersAsync(teams, cancellationToken);

    public async Task<IReadOnlySet<ApiName>> PrivateToOthersAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken)
    {
        var kept = await catalogue.ReadAsync(cancellationToken) ?? InternalCatalogue.Of([], DateTimeOffset.MinValue);
        var privates = await catalogue.PrivateApisAsync(cancellationToken);
        return kept.HiddenFrom(teams, privates).Concat(kept.GonePrivate(privates)).ToHashSet();
    }
}
