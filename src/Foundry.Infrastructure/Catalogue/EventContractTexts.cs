using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>Adapter of <see cref="IEventContractTextsGateway"/>: asks the published query of Test design the AsyncAPI contract Microcks holds.</summary>
internal sealed class EventContractTexts(IDesignEventContracts contracts) : IEventContractTextsGateway
{
    /// <summary>Microcks not answering is the catalogue's <see cref="CatalogueContractUnavailableException"/>.</summary>
    public async ValueTask<ImportedContractText?> EventContractOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return await contracts.ContractOfAsync(api, cancellationToken) is { } held ? new ImportedContractText(held.Artifact, held.Content) : null;
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueContractUnavailableException(unavailable);
        }
    }
}
