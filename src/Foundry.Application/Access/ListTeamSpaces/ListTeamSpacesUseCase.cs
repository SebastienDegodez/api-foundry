using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Lists the team spaces whose roles and rights the person may read (A2.2): their own; for an administrator of the instance,
/// those bound to a repository and those whose roles were decided too, since the identity provider does not list its groups.
/// </summary>
public sealed class ListTeamSpacesUseCase(IKeptRolesGateway kept, IBoundTeamSpaces bound, IUserAuthorization authorization)
{
    public async Task<TeamSpacesViewModel> HandleAsync(CancellationToken cancellationToken)
    {
        var spaces = authorization.TeamSpaces().Concat(authorization.AdministersTheInstance() ? await KnownAsync(cancellationToken) : []);
        return new TeamSpacesViewModel([.. spaces.Select(space => space.Value).Distinct().Order(StringComparer.Ordinal)]);
    }

    private async Task<IEnumerable<TeamSpaceId>> KnownAsync(CancellationToken cancellationToken) =>
        bound.Bound().Concat((await kept.ReadAllAsync(cancellationToken)).DecidedSpaces);
}
