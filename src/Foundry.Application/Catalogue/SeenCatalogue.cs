using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What the use cases that read the catalogue for a person read of the last pass (A5.2, NFR-A02): the catalogue as a person
/// of these teams sees it, the private APIs of other teams removed by the rule of the domain
/// (<see cref="InternalCatalogue.SeenBy"/>); none before the first pass. Takes its port as an argument.
/// </summary>
internal static class SeenCatalogue
{
    internal static async Task<InternalCatalogue?> ReadAsync(IKeptCatalogueGateway catalogue, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        await catalogue.ReadAsync(cancellationToken) is { } kept
            ? kept.SeenBy(teams, await catalogue.PrivateApisAsync(cancellationToken))
            : null;
}
