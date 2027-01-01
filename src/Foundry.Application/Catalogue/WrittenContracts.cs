using Foundry.Application.Catalogue.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The implementation of <see cref="IWrittenContracts"/>, and the one reading of the text of a contract an agent reads (FR-204): the version in
/// force, never the one of a pull request. No entry point: the downstream adapters call it through the interface.
/// </summary>
public sealed class WrittenContracts(IKeptCatalogueGateway catalogue, IApiContractTextsGateway texts, IEventContractTextsGateway events) : IWrittenContracts
{
    public async Task<WrittenContract> InForceAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken)
    {
        try
        {
            return await SeenAsync(await SeenCatalogue.ReadAsync(catalogue, teams, cancellationToken), api, texts, events, cancellationToken);
        }
        catch (Exception refused) when (refused is ApiNotInCatalogueException or ApiWithoutOwnerException or ContractTextNotOfferedException or ContractOnlyProposedException)
        {
            throw new NoContractInForceException(api);
        }
        catch (CatalogueContractUnavailableException)
        {
            throw new ContractInForceUnreadableException(api);
        }
    }

    /// <summary>The same in the words of the catalogue, whose refusals tell why.</summary>
    internal static async Task<WrittenContract> SeenAsync(
        InternalCatalogue? seen, ApiName api, IApiContractTextsGateway texts, IEventContractTextsGateway events, CancellationToken cancellationToken)
    {
        if (seen?.Entries.Named(api) is not { } entry)
        {
            throw new ApiNotInCatalogueException(api);
        }

        seen.RequireOwned(api);
        if (!entry.Api.HasScorableContract())
        {
            throw new ContractTextNotOfferedException(api);
        }

        var inForce = entry.Api.Identity with { Version = seen.LastVersionInForceOf(api) ?? throw new ContractOnlyProposedException(api) };
        var text = await (entry.Api.ServesEvents() ? events.EventContractOfAsync(inForce, cancellationToken) : texts.TextOfAsync(inForce, cancellationToken)) ?? throw new CatalogueContractUnavailableException();
        return new(inForce, text.Content);
    }
}
