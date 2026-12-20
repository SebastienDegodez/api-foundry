using Foundry.Domain.Catalogue;
using Foundry.Application.Shared;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadClientContractQuery"/> (FR-401, EP-004-S02): the contract in force of an API the catalogue holds,
/// read from Microcks as the page of its operations reads it, whose only server becomes the address of the mock of the API
/// in the Microcks at <c>mocks</c> (Q2). The command line hands it to Kiota, so that it sees no more than the page.
/// Refused with <see cref="ApiNotInCatalogueException"/> for an API the catalogue does not hold or that is private to a team of
/// which the caller is not (A5.2), with
/// <see cref="ContractOnlyProposedException"/> for an API whose contract is only proposed (Q3), with
/// <see cref="MockAddressUnknownException"/> when Foundry knows no address of Microcks, and with
/// <see cref="CatalogueContractUnavailableException"/> when Microcks holds no readable text of it.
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
        var entry = (await SeenCatalogue.ReadAsync(catalogue, authorization.TeamSpaces(), cancellationToken))?.Entries.Named(query.Api) ?? throw new ApiNotInCatalogueException(query.Api);
        if (entry.Proposal is not null)
        {
            throw new ContractOnlyProposedException(query.Api);
        }
        var microcks = mocks ?? throw new MockAddressUnknownException();
        var text = await texts.TextOfAsync(entry.Api.Identity, cancellationToken) ?? throw new CatalogueContractUnavailableException();
        return new ClientContractViewModel(entry.Api.Identity, served.PointedAt(text.Content, MockAddress.Of(microcks, entry.Api.Identity)));
    }
}
