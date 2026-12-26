using Foundry.Application.Catalogue.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The implementation of <see cref="ISeenApis"/>: the catalogue the last pass kept, as a person of these teams sees it, by the
/// rule of the domain (<c>PrivateApis.Hides</c>, A5.2). No entry point: the downstream adapters call it through the interface.
/// </summary>
public sealed class SeenApis(IKeptCatalogueGateway catalogue) : ISeenApis
{
    public async Task<bool> SeesAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        (await catalogue.ReadAsync(cancellationToken))?.Entries.Named(api) is not { } entry
        || (!entry.Import.Owner.IsCommon() && !(await catalogue.PrivateApisAsync(cancellationToken)).Hides(entry, teams));
}
