using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="ExplainApiRightsQuery"/> (A2.2): the right of each group and each person on an API the team space owns,
/// else <see cref="ApiNotOwnedBySpaceException"/>, and where it comes from, for its members and the administrators of the instance. Foundry does
/// not know who belongs to a group: it explains the group, never its members.
/// </summary>
public sealed class ExplainApiRightsUseCase(IKeptRolesGateway roles, IKeptApiRightsGateway given, ISpaceApis apis, IUserAuthorization authorization)
{
    public async Task<ExplainedApiRightsViewModel> HandleAsync(ExplainApiRightsQuery query, CancellationToken cancellationToken)
    {
        var (space, api) = query;
        SpaceMembers.RequireReading(authorization, space);
        await OwnedBySpace.RequireAsync(apis, authorization, space, api, cancellationToken);
        var explained = (await given.ReadAsync(space, cancellationToken)).Explain(await roles.ReadAsync(space, cancellationToken), api);
        return new ExplainedApiRightsViewModel(space.Value, api.Value, [.. explained.Select(ExplainedApiRightViewModel.Of)]);
    }
}
