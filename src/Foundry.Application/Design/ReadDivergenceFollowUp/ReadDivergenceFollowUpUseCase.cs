using Foundry.Application.Shared;
using Foundry.Application.Design.Published;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ReadDivergenceFollowUpQuery"/> (E2.6, E2.10): the follow-up of one divergence, read as
/// <see cref="ListDivergenceFollowUpsUseCase"/> reads each one (the same listing, settings and decisions, the same
/// <see cref="FollowedDivergenceViews"/>). <see cref="DivergenceNotFoundException"/> when the team space does not see it, one of
/// its own APIs. Changes nothing.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ReadDivergenceFollowUpUseCase(
    ITrafficDesignSources sources,
    ITeamDivergenceSettingsGateway settings,
    IKeptDivergenceDecisionsGateway journal,
    DivergenceDecisionsBound bound,
    IUserAuthorization user)
{
    public async ValueTask<FollowUpViewModel> HandleAsync(ReadDivergenceFollowUpQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var listed = await TrafficReads.Of(sources).ListedAsync(query.TeamSpaceId, cancellationToken);
        var handling = await settings.HandlingOfAsync(query.TeamSpaceId, cancellationToken);
        var decisions = new DivergenceDecisions(await journal.DecisionsAsync(query.TeamSpaceId, bound.Most, cancellationToken));
        var team = FollowedDivergenceViews.Of(listed, new DivergenceFollowUps(handling, decisions));
        return team.Find(query.Divergence)?.View() ?? throw new DivergenceNotFoundException(query.Divergence.Operation);
    }
}
