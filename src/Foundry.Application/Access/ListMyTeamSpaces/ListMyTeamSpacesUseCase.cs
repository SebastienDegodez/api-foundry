using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>
/// Lists the team spaces the person may work in, with their names (A2.2, §11 Isolation), so that they choose one and know where
/// they only read and which they administer. Anyone may ask: the answer is their own rights, none for a person without a role.
/// </summary>
public sealed class ListMyTeamSpacesUseCase(IKeptSpacesGateway kept, IUserAuthorization authorization)
{
    public async Task<MyTeamSpacesViewModel> HandleAsync(CancellationToken cancellationToken)
    {
        var named = await kept.ReadAsync(cancellationToken);
        var changeable = authorization.ChangeableTeamSpaces();
        var administered = authorization.AdministeredTeamSpaces();
        return new MyTeamSpacesViewModel([.. authorization.TeamSpaces()
            .OrderBy(space => space.Value, StringComparer.Ordinal)
            .Select(space => new MyTeamSpaceViewModel(space.Value, named.NameOf(space)?.Value, changeable.Contains(space), administered.Contains(space),
                changeable.Contains(space) ? [] : [.. authorization.ApisGivenToChange(space).Select(api => api.Value)]))]);
    }
}
