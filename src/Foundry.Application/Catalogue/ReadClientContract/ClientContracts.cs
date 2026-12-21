using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The contract in force of an API of the catalogue a person sees, read from Microcks as the page of its operations reads it,
/// whose only server becomes the address of its mock in the Microcks at <c>mocks</c> (FR-401, EP-004-S02 Q2), shared by the
/// query of a client's contract and the published contracts of the owner team (EP-007). Takes its ports as arguments.
/// Refused with <see cref="ApiNotInCatalogueException"/>, <see cref="ContractOnlyProposedException"/>,
/// <see cref="MockAddressUnknownException"/> or <see cref="CatalogueContractUnavailableException"/>.
/// </summary>
internal static class ClientContracts
{
    internal static async Task<ClientContractViewModel> InForceAsync(
        InternalCatalogue? seen, ApiName api, IApiContractTextsGateway texts, IMockServedContracts served, Uri? mocks, CancellationToken cancellationToken)
    {
        var entry = seen?.Entries.Named(api) ?? throw new ApiNotInCatalogueException(api);
        if (entry.Proposal is not null)
        {
            throw new ContractOnlyProposedException(api);
        }
        var microcks = mocks ?? throw new MockAddressUnknownException();
        var text = await texts.TextOfAsync(entry.Api.Identity, cancellationToken) ?? throw new CatalogueContractUnavailableException();
        return new ClientContractViewModel(entry.Api.Identity, served.PointedAt(text.Content, MockAddress.Of(microcks, entry.Api.Identity)));
    }
}
