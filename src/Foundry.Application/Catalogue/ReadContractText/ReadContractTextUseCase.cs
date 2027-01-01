using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadContractTextQuery"/> (FR-204, FR-205): the text of the contract in force of an API the person sees, part by part and
/// without its comments, so that an agent proposes a change of its very words. Refused as the download of the contract is
/// (<see cref="DownloadContractUseCase"/>), and with <see cref="ContractTextNotOfferedException"/> for a contract that is neither an OpenAPI nor an AsyncAPI one.
/// </summary>
public sealed class ReadContractTextUseCase(
    IKeptCatalogueGateway catalogue, IApiContractTextsGateway texts, IEventContractTextsGateway events, IUncommentedContracts uncommented, IUserAuthorization authorization)
{
    public async Task<ContractTextViewModel> HandleAsync(ReadContractTextQuery query, CancellationToken cancellationToken)
    {
        var seen = await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken);
        if (seen?.Entries.Named(query.Api) is not { } entry)
        {
            throw new ApiNotInCatalogueException(query.Api);
        }

        seen.RequireOwned(query.Api);
        if (!entry.Api.HasScorableContract())
        {
            throw new ContractTextNotOfferedException(query.Api);
        }

        var inForce = entry.Api.Identity with { Version = seen.LastVersionInForceOf(query.Api) ?? throw new ContractOnlyProposedException(query.Api) };
        var text = await (entry.Api.ServesEvents() ? events.EventContractOfAsync(inForce, cancellationToken) : texts.TextOfAsync(inForce, cancellationToken)) ?? throw new CatalogueContractUnavailableException();
        return new(inForce, ContractExcerpt.Of(uncommented.WithoutComments(text.Content), query.Asked));
    }
}
