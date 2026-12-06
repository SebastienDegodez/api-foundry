using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="DecideDivergenceCommand"/> (E2.10, E2.6, principle 1): the choice must be one of the three
/// (<see cref="DivergenceChoiceUnknownException"/> otherwise) and the divergence one the team space sees now, its own or a
/// common API's (<see cref="DivergenceNotFoundException"/> otherwise, §11 Isolation: another team's divergence answers the
/// same as one that no longer shows). A choice that repeats the one standing changes nothing and is not journaled; once
/// the journal holds as many decisions as its <see cref="DivergenceDecisionsBound"/>, the next one is refused with
/// <see cref="DivergenceDecisionsFullException"/>; both are checked on the journal as it holds when the decision is
/// appended, in one step. Otherwise the decision is journaled with its decider and its time, and the follow-up of the
/// divergence is answered as it now stands.
/// </summary>
public sealed class DecideDivergenceUseCase(
    ListFieldDivergencesUseCase divergences,
    ITeamDivergenceSettingsGateway settings,
    IDivergenceDecisionJournalGateway journal,
    TimeProvider clock,
    DivergenceDecisionsBound bound)
{
    private readonly FollowedDivergences followed = new(divergences, settings, journal, bound);

    public FollowUpViewModel Handle(DecideDivergenceCommand command)
    {
        var choice = DivergenceChoiceExtensions.Named(command.Choice) ?? throw new DivergenceChoiceUnknownException();
        var teamSpaceId = command.TeamSpaceId;
        var divergence = Seen(followed.Of(teamSpaceId), command.Divergence);
        var verdict = new DivergenceVerdict(divergence.Subject, choice);
        journal.Record(
            teamSpaceId,
            new DivergenceDecided(verdict, new DivergenceStamp(command.Decider, clock.GetUtcNow())),
            bound.Most,
            held => Admits(held, verdict, bound.Most));
        return Seen(followed.Of(teamSpaceId), command.Divergence).View();
    }

    /// <summary>Whether the journal, as it holds now, takes the verdict: not when it repeats the one standing; refused once it holds its limit.</summary>
    private static bool Admits(IReadOnlyList<DivergenceDecided> held, DivergenceVerdict verdict, int limit)
    {
        if (new DivergenceDecisions(held).Repeats(verdict))
        {
            return false;
        }

        return held.Count < limit ? true : throw new DivergenceDecisionsFullException(limit);
    }

    private static FollowedDivergences.FollowedDivergence Seen(FollowedDivergences.Followed team, DivergenceReference reference) =>
        team.Find(reference) ?? throw new DivergenceNotFoundException(reference.Operation);
}
