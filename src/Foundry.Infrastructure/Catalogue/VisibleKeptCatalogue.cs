using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The catalogue the portal reads (A5.2): the internal view the store of the projection kept, and the private APIs the
/// journal of the visibility holds, which each use case hides from the other teams (<see cref="InternalCatalogue.SeenBy"/>).
/// It filters nothing itself.
/// </summary>
internal sealed class VisibleKeptCatalogue(IKeptCatalogueGateway store, IKeptVisibilitiesGateway visibilities) : IKeptCatalogueGateway
{
    public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => store.ReadAsync(cancellationToken);

    public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => visibilities.PrivateApisAsync(cancellationToken);
}
