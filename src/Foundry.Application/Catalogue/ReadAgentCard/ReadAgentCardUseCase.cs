using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadAgentCardQuery"/>: the card the last pass published, for whoever sees the API, and what to correct in the one it refused,
/// for the owner team alone. An API the person does not see is refused as an unknown one (<see cref="ApiNotInCatalogueException"/>), and one no
/// team owns with <see cref="ApiWithoutOwnerException"/>.
/// </summary>
public sealed class ReadAgentCardUseCase(IKeptCatalogueGateway catalogue, IKeptAgentCardsGateway cards, IAgentCardReaderGateway reader, IUserAuthorization authorization)
{
    public async Task<ApiAgentCardViewModel> HandleAsync(ReadAgentCardQuery query, CancellationToken cancellationToken)
    {
        var owner = await TeamWordsReaders.OwnerForAsync(catalogue, authorization, query.Api, cancellationToken);
        var kept = await cards.OfAsync(query.Api, cancellationToken);
        return new ApiAgentCardViewModel(
            owner,
            kept.Published is { } published ? AgentCardViewModel.Of(reader.Read(published.Text.Written), published.Text.ChangedAt) : null,
            owner.FirstTeamAmong(authorization.TeamSpaces()) is null ? null : kept.Refused);
    }
}
