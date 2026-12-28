using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.UnitTest.Guides;

/// <summary>The catalogue of the last pass, with the APIs their team made private.</summary>
internal sealed class HidingCatalogue(IKeptCatalogueGateway kept, PrivateApis hidden) : IKeptCatalogueGateway
{
    public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => kept.ReadAsync(cancellationToken);

    public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => Task.FromResult(hidden);
}
