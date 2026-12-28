using Foundry.Application.Shared;
namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ListFieldDivergencesQuery"/> (E2.9, E2.10, E2.11): the listing of <see cref="FieldDivergenceLists"/>,
/// each contract the team space owns or shares compared field by field with the calls of its flows. Computed when read,
/// from the traffic kept: no score, no verdict (principle 7). Reads only.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ListFieldDivergencesUseCase(ITrafficDesignSources sources, IUserAuthorization user)
{
    public async ValueTask<FieldDivergenceListViewModel> HandleAsync(ListFieldDivergencesQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        return await TrafficReads.Of(sources).ListedAsync(query.TeamSpaceId, cancellationToken);
    }
}
