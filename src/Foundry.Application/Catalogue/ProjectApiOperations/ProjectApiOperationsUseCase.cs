using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectApiOperationsCommand"/> (FR-103), after <see cref="ProjectCatalogueUseCase"/> in the same pass:
/// for each API of the catalogue the pass kept, whatever its owner, the text of its contract read from Microcks
/// (<see cref="RetrieveImportedContractTextUseCase"/>, Test design) and its operations described by Contract governance
/// (<see cref="DescribeContractOperationsUseCase"/>), kept for its version by <see cref="IApiOperationsStoreGateway"/>. An
/// API whose contract cannot be described (none in Microcks, a text that cannot be read or is no OpenAPI 3.x document,
/// Microcks not answering for it) keeps the operations kept before, and the others are described.
/// </summary>
public sealed class ProjectApiOperationsUseCase(
    ICatalogueStoreGateway catalogue,
    RetrieveImportedContractTextUseCase texts,
    DescribeContractOperationsUseCase descriptions,
    IApiOperationsStoreGateway operations)
{
    public void Handle(ProjectApiOperationsCommand command)
    {
        foreach (var entry in catalogue.Read()?.Entries ?? CatalogueEntries.None)
        {
            Describe(entry.Api.Identity);
        }
    }

    private void Describe(ApiIdentity api)
    {
        if (TextOf(api) is { } text && descriptions.Describe(text.Content) is { } described)
        {
            operations.Write(api, described);
        }
    }

    /// <summary>The text of the contract of the API; none when it cannot be read now.</summary>
    private ImportedContractText? TextOf(ApiIdentity api)
    {
        try
        {
            return texts.Handle(new RetrieveImportedContractTextQuery(api));
        }
        catch (Exception unreadable) when (unreadable is MicrocksUnavailableException or ContractNotReadableException or ContractNotSupportedException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }
}
