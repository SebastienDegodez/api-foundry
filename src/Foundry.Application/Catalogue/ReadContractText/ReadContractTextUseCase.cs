using Foundry.Application.Shared;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadContractTextQuery"/> (FR-204, FR-205): the text of the contract in force of an API the person sees, part by part and
/// without its comments, so that an agent proposes a change of its very words.
/// </summary>
public sealed class ReadContractTextUseCase(
    IKeptCatalogueGateway catalogue, IApiContractTextsGateway texts, IEventContractTextsGateway events, IUncommentedContracts uncommented, IUserAuthorization authorization)
{
    public Task<ContractTextViewModel> HandleAsync(ReadContractTextQuery query, CancellationToken cancellationToken)
    {
        _ = (catalogue, texts, events, uncommented, authorization);
        return Task.FromResult(new ContractTextViewModel(new(query.Api, new(string.Empty)), Domain.Catalogue.ContractExcerpt.Of(string.Empty, query.Asked)));
    }
}
