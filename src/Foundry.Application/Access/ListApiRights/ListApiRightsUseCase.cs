using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="ListApiRightsQuery"/> (A2.2): the rights in force on single APIs of the team space, the APIs it owns that
/// the caller sees and the journal of the decisions, for its members and the administrators of the instance. What
/// was decided on a private API the caller must not be told of is left out.
/// </summary>
public sealed class ListApiRightsUseCase(IKeptApiRightsGateway kept, ISpaceApis apis, IUserAuthorization authorization)
{
    public async Task<ApiRightsViewModel> HandleAsync(ListApiRightsQuery query, CancellationToken cancellationToken)
    {
        SpaceMembers.RequireReading(authorization, query.Space);
        var teams = authorization.TeamSpaces();
        var owned = await apis.OwnedByAsync(query.Space, teams, cancellationToken);
        var hidden = await apis.HiddenFromAsync(teams, cancellationToken);
        return ApiRightsViewModel.Of(owned, (await kept.ReadAsync(query.Space, cancellationToken)).Except(hidden));
    }
}
