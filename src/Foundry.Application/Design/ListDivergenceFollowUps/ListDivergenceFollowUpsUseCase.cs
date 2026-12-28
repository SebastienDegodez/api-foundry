using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Design.DivergenceFollowUpsViewModel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ListDivergenceFollowUpsQuery"/> (E2.6, E2.10, §14): one follow-up per divergence the team space sees
/// now, in their order, by the team's divergence settings and the decisions of its journal; the team's mode, update mode,
/// the treatment of each rule of the catalogue and the APIs whose mode it overrides. An alert is computed when read, as
/// the divergences are; nothing is written, no pull request is opened and no pipeline fails.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ListDivergenceFollowUpsUseCase(
    ITrafficDesignSources sources,
    ITeamDivergenceSettingsGateway settings,
    IKeptDivergenceDecisionsGateway journal,
    DivergenceDecisionsBound bound,
    IUserAuthorization user)
{
    public async ValueTask<DivergenceFollowUpsViewModel> HandleAsync(ListDivergenceFollowUpsQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var listed = await TrafficReads.Of(sources).ListedAsync(query.TeamSpaceId, cancellationToken);
        var handling = await settings.HandlingOfAsync(query.TeamSpaceId, cancellationToken);
        var decisions = new DivergenceDecisions(await journal.DecisionsAsync(query.TeamSpaceId, bound.Most, cancellationToken));
        var team = FollowedDivergenceViews.Of(listed, new DivergenceFollowUps(handling, decisions));
        var followUps = team.Divergences.Select(divergence => divergence.View()).ToValueList();
        return new DivergenceFollowUpsViewModel(
            handling.Modes.Team.Identifier(),
            handling.Policy.Update.Identifier(),
            DivergenceRule.Values
                .Select(rule => new RuleTreatmentView(rule.Identifier(), handling.Policy.Treatments.Of(rule).Identifier()))
                .ToValueList(),
            handling.Modes.Apis
                .Select(api => new ApiModeView(api.Key.Name.Value, api.Key.Version.Value, api.Value.Identifier()))
                .OrderBy(api => api.ApiName, StringComparer.Ordinal)
                .ThenBy(api => api.ApiVersion, StringComparer.Ordinal)
                .ToValueList(),
            followUps,
            followUps.Count(followUp => followUp.Alert));
    }
}
