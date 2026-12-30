using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The contract Microcks holds of the version in force, the AsyncAPI one of an Events API included: asked of the published query of
/// Test design once Microcks holds no OpenAPI one. Microcks not answering is the catalogue's
/// <see cref="CatalogueMicrocksUnavailableException"/>, for both.
/// </summary>
internal sealed class ImportedContractsWithEvents(IImportedContracts openApi, IDesignEventContracts events) : IImportedContracts
{
    public async ValueTask<ContractDocument> InForceAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return await openApi.InForceAsync(api, cancellationToken);
        }
        catch (CatalogueContractUnavailableException none)
        {
            return await EventContractAsync(api, cancellationToken) ?? throw new CatalogueContractUnavailableException(none);
        }
    }

    private async ValueTask<ContractDocument?> EventContractAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return await events.ContractOfAsync(api, cancellationToken) is { } held ? new ContractDocument(held.Artifact, held.Content) : null;
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueMicrocksUnavailableException(unavailable);
        }
    }
}
