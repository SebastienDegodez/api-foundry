using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>The same texts and operations, the channels of an Events API with the mock Microcks holds of it, asked of the published query of Test design.</summary>
internal sealed class TextsWithEventMocks(IApiContractTextsGateway texts, IDesignEventMocks mocks) : IApiContractTextsGateway
{
    public ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) => texts.TextOfAsync(api, cancellationToken);

    public ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken) => texts.OperationsAsync(content, cancellationToken);

    /// <summary>Microcks not answering is the catalogue's <see cref="CatalogueContractUnavailableException"/>, for the mock as for the operations.</summary>
    public async ValueTask<CatalogueOperationDescription?> EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        if (await texts.EventOperationsAsync(api, cancellationToken) is not { Channels: { } channels } described)
        {
            return null;
        }

        try
        {
            return described with { Channels = channels with { Mocks = await mocks.MocksOfAsync(api, cancellationToken) is { } held ? PublishedEventMocks.Of(held) : null } };
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueContractUnavailableException(unavailable);
        }
    }
}
