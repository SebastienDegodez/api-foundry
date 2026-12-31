using Foundry.Application.Shared;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="CheckApiFollowedQuery"/> (FR-303): as <see cref="CheckApiSeenUseCase"/> does, <see cref="ApiNotInCatalogueException"/> for an
/// API the caller does not see, unless their team is still subscribed to it: the subscription to an API that is gone, or private since, is withdrawn.
/// </summary>
public sealed class CheckApiFollowedUseCase(IKeptCatalogueGateway catalogue, IConsumerTeamsGateway teams, IUserAuthorization authorization)
{
    public async Task HandleAsync(CheckApiFollowedQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireTeamMember(query.TeamSpace);
        if ((await teams.SubscribedAsync(cancellationToken)).OfTeam(query.TeamSpace, query.Api).Count == 0)
        {
            (await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken)).RequireSeen(query.Api);
        }
    }
}
