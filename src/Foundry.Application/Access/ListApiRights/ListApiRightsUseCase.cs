using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="ListApiRightsQuery"/> (A2.2): the rights in force on single APIs of the team space, the APIs it owns that
/// the caller sees and the journal of the decisions, for an administrator of the instance alone.
/// </summary>
public sealed class ListApiRightsUseCase(IKeptApiRightsGateway kept, ISpaceApis apis, IUserAuthorization authorization)
{
    public async Task<ApiRightsViewModel> HandleAsync(ListApiRightsQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var owned = await apis.OwnedByAsync(query.Space, authorization.TeamSpaces(), cancellationToken);
        return ApiRightsViewModel.Of(owned, await kept.ReadAsync(query.Space, cancellationToken));
    }
}
