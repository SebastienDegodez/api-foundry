using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IImportedContracts"/> (FR-301): asks Test design's published
/// <see cref="IDesignImportedContractTexts"/> and translates its plain record into the contract document of the catalogue.
/// A contract Microcks does not hold, or holds as no OpenAPI contract, is refused with the catalogue's own
/// <see cref="CatalogueContractUnavailableException"/>; Microcks not answering is the catalogue's own
/// <see cref="CatalogueMicrocksUnavailableException"/>, which no pass tolerates.
/// </summary>
public sealed class TestDesignImportedContracts(IDesignImportedContractTexts texts) : IImportedContracts
{
    public async ValueTask<ContractDocument> InForceAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            var text = await texts.TextOfAsync(api, cancellationToken);
            return ContractDocument.OfImported(api, text is null ? null : new ContractDocument(text.Artifact, text.Content));
        }
        catch (Exception unavailable) when (unavailable is ImportedApiNotFoundException or ContractNotSupportedException)
        {
            throw new CatalogueContractUnavailableException(unavailable);
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueMicrocksUnavailableException(unavailable);
        }
    }
}
