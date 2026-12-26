using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The contract of an API of the catalogue a person sees, in force or at the version asked, read from Microcks as the page of
/// its operations reads it, whose only server becomes the address of the mock of that version in the Microcks at <c>mocks</c>
/// (FR-401, FR-405, EP-004-S02 Q2, EP-004-S04 Q1), shared by the query of a client's contract and the published contracts of
/// the owner team (EP-007). Takes its ports as arguments.
/// Refused with <see cref="ApiNotInCatalogueException"/>, <see cref="ApiWithoutOwnerException"/> (A4.2), <see cref="ContractOnlyProposedException"/>,
/// <see cref="MockAddressUnknownException"/>, <see cref="ContractVersionNotServedException"/> or
/// <see cref="CatalogueContractUnavailableException"/>.
/// </summary>
internal static class ClientContracts
{
    internal static async Task<ClientContractViewModel> ServedAsync(
        InternalCatalogue? catalogue, ReadClientContractQuery query, IApiContractTextsGateway texts, IMockServedContracts served, Uri? mocks, CancellationToken cancellationToken)
    {
        if (catalogue is not { } seen || seen.Entries.Named(query.Api) is not { } entry)
        {
            throw new ApiNotInCatalogueException(query.Api);
        }
        seen.RequireOwned(query.Api);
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
