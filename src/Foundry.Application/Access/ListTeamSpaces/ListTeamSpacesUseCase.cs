using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;

namespace Foundry.Application.Access;

/// <summary>
/// Lists the team spaces an administrator of the instance may choose among to give roles (A2.2): those bound to a
/// repository, those whose roles were decided and their own, since the identity provider does not list its groups.
/// </summary>
public sealed class ListTeamSpacesUseCase(IKeptRolesGateway kept, IBoundTeamSpaces bound, IUserAuthorization authorization)
{
    public async Task<TeamSpacesViewModel> HandleAsync(CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var decided = (await kept.ReadAllAsync(cancellationToken)).DecidedSpaces;
        var spaces = bound.Bound().Concat(decided).Concat(authorization.TeamSpaces());
        return new TeamSpacesViewModel([.. spaces.Select(space => space.Value).Distinct().Order(StringComparer.Ordinal)]);
    }
}
