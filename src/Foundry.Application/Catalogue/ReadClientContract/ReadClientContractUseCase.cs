using Foundry.Application.Shared;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadClientContractQuery"/> (FR-401, FR-405, EP-004-S02, EP-004-S04): the contract of an API the
/// catalogue holds, in force or at the version asked (the one a lock of Kiota fixes), read from Microcks as the page of its
/// operations reads it, whose only server becomes the address of the mock of that version of the API in the Microcks at
/// <c>mocks</c> (Q2). The command line hands it to Kiota, so that it sees no more than the page.
/// Refused with <see cref="ApiNotInCatalogueException"/> for an API the catalogue does not hold or that is private to a team of
/// which the caller is not (A5.2), with
/// <see cref="ContractOnlyProposedException"/> for an API whose contract is only proposed (Q3), with
/// <see cref="MockAddressUnknownException"/> when Foundry knows no address of Microcks, with
/// <see cref="ContractVersionNotServedException"/> when the version asked was never in force (only proposed by a pull
/// request, or after the one in force) or Microcks holds no text of it, and with
/// <see cref="CatalogueContractUnavailableException"/> when Microcks holds no readable text of the version in force.
/// </summary>
public sealed class ReadClientContractUseCase(
    IKeptCatalogueGateway catalogue,
    IApiContractTextsGateway texts,
    IMockServedContracts served,
    Uri? mocks,
    IUserAuthorization authorization)
{
    public async Task<ClientContractViewModel> HandleAsync(ReadClientContractQuery query, CancellationToken cancellationToken) =>
        await ClientContracts.ServedAsync(await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken), query, texts, served, mocks, cancellationToken);
}
