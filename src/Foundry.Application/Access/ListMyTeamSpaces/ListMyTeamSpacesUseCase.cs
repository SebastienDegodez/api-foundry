using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>
/// Lists the team spaces the person may work in (A2.2, §11 Isolation), so that they choose one and know where they only read.
/// Anyone may ask: the answer is their own rights, none for a person without a role.
/// </summary>
public sealed class ListMyTeamSpacesUseCase(IUserAuthorization authorization)
{
    public MyTeamSpacesViewModel Handle()
    {
        var changeable = authorization.ChangeableTeamSpaces();
        return new MyTeamSpacesViewModel([.. authorization.TeamSpaces()
            .OrderBy(space => space.Value, StringComparer.Ordinal)
            .Select(space => changeable.Contains(space)
                ? new MyTeamSpaceViewModel(space.Value, Changeable: true, [])
                : new MyTeamSpaceViewModel(space.Value, Changeable: false, [.. authorization.ApisGivenToChange(space).Select(api => api.Value)]))]);
    }
}
