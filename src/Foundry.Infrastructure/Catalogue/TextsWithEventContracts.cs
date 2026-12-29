using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The texts of the contracts, the operations of an Events API with the text of their AsyncAPI contract, asked of the
/// published query of Test design, from which the points of this contract are counted, and its channels, asked of that of Contract governance.
/// </summary>
internal sealed class TextsWithEventContracts(IApiContractTextsGateway texts, IDesignEventContracts contracts, IContractChannels channels) : IApiContractTextsGateway
{
    public ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) => texts.TextOfAsync(api, cancellationToken);

    public ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken) => texts.OperationsAsync(content, cancellationToken);

    /// <summary>Microcks not answering is the catalogue's <see cref="CatalogueContractUnavailableException"/>, for the contract as for the operations.</summary>
    public async ValueTask<CatalogueOperationDescription?> EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return await texts.EventOperationsAsync(api, cancellationToken) is { } described
                ? Held(described, (await contracts.ContractOfAsync(api, cancellationToken))?.Content)
                : null;
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueContractUnavailableException(unavailable);
        }
    }

    private CatalogueOperationDescription Held(CatalogueOperationDescription described, string? text) => described with
    {
        Text = text,
        EventContractHeld = text is not null,
        Channels = text is not null && channels.Channels(text) is { } read ? PublishedChannels.Of(read) : CatalogueChannels.Unreadable,
    };
}
