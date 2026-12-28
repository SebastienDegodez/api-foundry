using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadRawAgentCardQuery"/>: the last valid card, character for character, for whoever sees the API; refused with
/// <see cref="AgentCardNotFoundException"/> when none is published. The refusals of the page of the card come first
/// (<see cref="ReadAgentCardUseCase"/>): nothing tells the card of an API the person does not see.
/// </summary>
public sealed class ReadRawAgentCardUseCase(IKeptCatalogueGateway catalogue, IKeptAgentCardsGateway cards, IUserAuthorization authorization)
{
    public async Task<string> HandleAsync(ReadRawAgentCardQuery query, CancellationToken cancellationToken)
    {
        await TeamWordsReaders.OwnerForAsync(catalogue, authorization, query.Api, cancellationToken);
        return (await cards.OfAsync(query.Api, cancellationToken)).Published?.Text.Written ?? throw new AgentCardNotFoundException(query.Api);
    }
}
