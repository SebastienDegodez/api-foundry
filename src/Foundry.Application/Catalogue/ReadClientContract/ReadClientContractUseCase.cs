using Foundry.Domain.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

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
    public async Task<ClientContractViewModel> HandleAsync(ReadClientContractQuery query, CancellationToken cancellationToken)
    {
        if (await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken) is not { } seen || seen.Entries.Named(query.Api) is not { } entry)
        {
            throw new ApiNotInCatalogueException(query.Api);
        }
        if (entry.Proposal is not null)
        {
            throw new ContractOnlyProposedException(query.Api);
        }
        var microcks = mocks ?? throw new MockAddressUnknownException();
        var api = query.Version is null ? entry.Api.Identity : entry.Api.Identity with { Version = query.Version };
        if (!seen.HasBeenInForce(api))
        {
            throw new ContractVersionNotServedException(query.Api, api.Version);
        }
        var text = await texts.TextOfAsync(api, cancellationToken) ?? throw NotServed(query);
        return new ClientContractViewModel(api, served.PointedAt(text.Content, MockAddress.Of(microcks, api)));
    }

    private static Exception NotServed(ReadClientContractQuery query) =>
        query.Version is null ? new CatalogueContractUnavailableException() : new ContractVersionNotServedException(query.Api, query.Version);
}
