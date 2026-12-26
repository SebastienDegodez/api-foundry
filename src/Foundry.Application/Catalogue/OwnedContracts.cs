using Foundry.Application.Catalogue.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The implementation of <see cref="IOwnedContracts"/> (EP-007): the owner team of an API in the catalogue the last pass kept
/// (<c>InternalCatalogue.OwnerTeamOf</c>), and its contract in force as the catalogue a person of these teams sees serves it
/// (A5.2), pointed at its mock in the Microcks at <c>mocks</c>, its refusals told in the published language
/// (<see cref="NoContractInForceException"/>, <see cref="ContractInForceUnreadableException"/>). No entry point: the
/// downstream adapters call it through the interface.
/// </summary>
public sealed class OwnedContracts(IKeptCatalogueGateway catalogue, IApiContractTextsGateway texts, IMockServedContracts served, Uri? mocks) : IOwnedContracts
{
    public async Task<TeamSpaceId?> OwnerTeamOfAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        (await catalogue.ReadAsync(cancellationToken))?.OwnerTeamOf(api, teams);

    public async Task<ContractInForce> ContractInForceAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken)
    {
        try
        {
            var contract = await ClientContracts.ServedAsync(await SeenCatalogue.ReadAsync(catalogue, teams, cancellationToken), new ReadClientContractQuery(api), texts, served, mocks, cancellationToken);
            return new ContractInForce(contract.Api, contract.Content);
        }
        catch (Exception refused) when (refused is ApiNotInCatalogueException or ContractOnlyProposedException or ApiWithoutOwnerException)
        {
            throw new NoContractInForceException(api);
        }
        catch (Exception refused) when (refused is MockAddressUnknownException or CatalogueContractUnavailableException)
        {
            throw new ContractInForceUnreadableException(api);
        }
    }
}
