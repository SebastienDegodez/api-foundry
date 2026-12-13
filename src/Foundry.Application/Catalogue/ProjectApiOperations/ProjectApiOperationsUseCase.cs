using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectApiOperationsCommand"/> (FR-103), after <see cref="ProjectCatalogueUseCase"/> in the same pass:
/// for each REST API of the catalogue the pass kept, whatever its owner, the text of its contract read from Microcks and its
/// operations described, both through <see cref="IApiContractTextsGateway"/>, kept for its version by
/// <see cref="IApiOperationsStoreGateway"/>. An API whose contract cannot be described (none in Microcks, a text that
/// cannot be read or is no OpenAPI 3.x document, Microcks not answering for it) keeps the operations kept before, and the
/// others are described. An Events or GraphQL API, of which Microcks holds no OpenAPI contract, is never described
/// (EP-001-S16).
/// </summary>
public sealed class ProjectApiOperationsUseCase(
    ICatalogueStoreGateway catalogue,
    IApiContractTextsGateway contracts,
    IApiOperationsStoreGateway operations)
{
    public void Handle(ProjectApiOperationsCommand command)
    {
        foreach (var entry in (catalogue.Read()?.Entries ?? CatalogueEntries.None).Where(entry => entry.Api.HasOpenApiContract()))
        {
            Describe(entry.Api.Identity);
        }
    }

    private void Describe(ApiIdentity api)
    {
        if (TextOf(api) is { } text && contracts.Operations(text.Content) is { } described)
        {
            operations.Write(api, described);
        }
    }

    /// <summary>The text of the contract of the API; none when it cannot be read now.</summary>
    private ImportedContractText? TextOf(ApiIdentity api)
    {
        try
        {
            return contracts.TextOf(api);
        }
        catch (Exception unreadable) when (unreadable is MicrocksUnavailableException or ContractNotReadableException or ContractNotSupportedException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }
}
