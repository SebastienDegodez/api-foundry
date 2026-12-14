using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ReadDivergenceFollowUpQuery"/> (E2.6, E2.10): the follow-up of one divergence, read as
/// <see cref="ListDivergenceFollowUpsUseCase"/> reads each one (the same listing, settings and decisions, the same
/// <see cref="FollowedDivergenceViews"/>). <see cref="DivergenceNotFoundException"/> when the team space does not see it, its
/// own or a common API's. Changes nothing.
/// </summary>
public sealed class ReadDivergenceFollowUpUseCase(
    IFieldDivergenceSources sources,
    ITeamDivergenceSettingsGateway settings,
    IDivergenceDecisionJournalGateway journal,
    DivergenceDecisionsBound bound)
{
    public FollowUpViewModel Handle(ReadDivergenceFollowUpQuery query)
    {
        var listed = FieldDivergenceLists.Listed(sources, query.TeamSpaceId);
        var handling = settings.HandlingOf(query.TeamSpaceId);
        var decisions = new DivergenceDecisions(journal.Decisions(query.TeamSpaceId, bound.Most));
        var team = FollowedDivergenceViews.Of(listed, new DivergenceFollowUps(handling, decisions));
        return team.Find(query.Divergence)?.View() ?? throw new DivergenceNotFoundException(query.Divergence.Operation);
    }
}
