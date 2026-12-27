using Foundry.Application.Catalogue.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The implementation of <see cref="IApiReaders"/>: the API in the catalogue the last pass kept, as a person of these teams sees
/// it (<see cref="SeenCatalogue"/>). No entry point: the downstream adapters call it through the interface.
/// </summary>
public sealed class ApiReaders(IKeptCatalogueGateway catalogue) : IApiReaders
{
    public async Task<ApiReader> OfAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        (await SeenCatalogue.ReadAsync(catalogue, teams, cancellationToken))?.Entries.Named(api) is { } entry && !entry.Import.Owner.IsCommon()
            ? ReaderOf(entry, teams)
            : ApiReader.Nobody;

    public async Task<IReadOnlyList<ApiName>> ReadableAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        await SeenCatalogue.ReadAsync(catalogue, teams, cancellationToken) is { } seen
            ? [.. seen.Entries.Where(entry => !entry.Import.Owner.IsCommon()).Select(entry => entry.Api.Identity.Name)]
            : [];

    private static ApiReader ReaderOf(CatalogueEntry entry, IReadOnlyCollection<TeamSpaceId> teams) =>
        entry.OwnerTeamAmong(teams) is null ? ApiReader.Company : ApiReader.OwnerTeam;
}
