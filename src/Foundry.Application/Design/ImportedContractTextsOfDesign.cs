using Foundry.Application.Design.Published;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The implementation of <see cref="IDesignImportedContractTexts"/>: the text of the contract Microcks holds for an imported
/// API, read through <see cref="IMicrocksContractsGateway"/>, as a plain record. No entry point: the catalogue's adapter calls
/// it through the interface, the composition root registers it.
/// </summary>
public sealed class ImportedContractTextsOfDesign(IMicrocksContractsGateway microcks) : IDesignImportedContractTexts
{
    public PublishedImportedContractText? TextOf(ApiIdentity api) =>
        microcks.ContractOf(api) is { } contract ? new PublishedImportedContractText(contract.Name, contract.Content) : null;

    public async ValueTask<PublishedImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await microcks.ContractOfAsync(api, cancellationToken) is { } contract ? new PublishedImportedContractText(contract.Name, contract.Content) : null;
}
