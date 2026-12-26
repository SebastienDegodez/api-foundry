using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The catalogue everything Foundry shows is read from, without the APIs deleted now (A2.9): the page, the contract, the search, the
/// contexts for an agent, the tools of MCP, the command line, the SDK, the rights and the assignments of such an API answer as those of an
/// API that does not exist, from the next request on. <paramref name="whole"/> keeps it as the last pass read it, for the day it is restored.
/// </summary>
internal sealed class CatalogueWithoutDeleted(IKeptCatalogueGateway whole, IDeletedApis deletions) : IKeptCatalogueGateway
{
    public async Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken)
    {
        var deleted = await deletions.DeletedAsync(cancellationToken);
        return (await whole.ReadAsync(cancellationToken))?.Without(deleted);
    }

    public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => whole.PrivateApisAsync(cancellationToken);
}
