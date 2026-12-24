using Foundry.Application.Catalogue.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The implementation of <see cref="IContractsInForce"/> (EP-007): the catalogue the last pass kept, by the rule of the domain
/// (<c>InternalCatalogue.VersionInForceOf</c>), and the mocks of the Microcks at <c>mocks</c>. No entry point: the downstream
/// adapters call it through the interface.
/// </summary>
public sealed class ContractsInForce(IKeptCatalogueGateway catalogue, Uri? mocks) : IContractsInForce
{
    public async Task<ApiVersion?> VersionOfAsync(ApiName api, CancellationToken cancellationToken) =>
        (await catalogue.ReadAsync(cancellationToken))?.VersionInForceOf(api);

    public string? MockOf(ApiIdentity api) => mocks is null ? null : MockAddress.Of(mocks, api).Value;
}
