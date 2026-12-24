using Foundry.Application.Design.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="DecideDivergenceCommand"/> (E2.10, E2.6, principle 1), for a user who may change the traffic of the
/// team space (<see cref="TrafficChangeMissingException"/> otherwise, A2.2): the choice must be one of the three
/// (<see cref="DivergenceChoiceUnknownException"/> otherwise) and the divergence one the team space sees now, its own or a
/// common API's (<see cref="DivergenceNotFoundException"/> otherwise, §11 Isolation: another team's divergence answers the
/// same as one that no longer shows). A choice that repeats the one standing changes nothing and is not journaled; once
/// the journal holds as many decisions as its <see cref="DivergenceDecisionsBound"/>, the next one is refused with
/// <see cref="DivergenceDecisionsFullException"/>; both are checked on the journal as it holds when the decision is
/// appended, in one step. Otherwise the decision is journaled with its decider and its time. Answers nothing: the caller
/// reads the follow-up of the divergence again with <see cref="ListDivergenceFollowUpsUseCase"/>.
/// </summary>
public sealed class DecideDivergenceUseCase(
    ITrafficDesignSources sources,
    IDivergenceDecisionSources reads,
    IDivergenceDecisionJournalGateway journal,
    TimeProvider clock,
    DivergenceDecisionsBound bound)
{
    public async Task HandleAsync(DecideDivergenceCommand command, CancellationToken cancellationToken)
    {
        reads.User().RequireTrafficChange(command.TeamSpaceId);
        var choice = DivergenceChoiceExtensions.Named(command.Choice) ?? throw new DivergenceChoiceUnknownException();
        var teamSpaceId = command.TeamSpaceId;
        var divergence = Seen(await FollowedAsync(teamSpaceId, cancellationToken), command.Divergence);
        var verdict = new DivergenceVerdict(divergence.Subject, choice);
        await journal.RecordAsync(
            teamSpaceId,
            new DivergenceDecided(verdict, new DivergenceStamp(command.Decider, clock.GetUtcNow())),
            bound.Most,
            held => Admits(held, verdict, bound.Most),
            cancellationToken);
    }

    /// <summary>The divergences the team space sees now, read as the follow-ups read them: listing, settings, journal.</summary>
    private async ValueTask<FollowedDivergenceViews.Followed> FollowedAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        var listed = await TrafficReads.Of(sources).ListedAsync(teamSpaceId, cancellationToken);
        var handling = await reads.HandlingOfAsync(teamSpaceId, cancellationToken);
        var decisions = new DivergenceDecisions(await journal.DecisionsAsync(teamSpaceId, bound.Most, cancellationToken));
        return FollowedDivergenceViews.Of(listed, new DivergenceFollowUps(handling, decisions));
    }

    /// <summary>
    /// Whether the journal, as it holds now, takes the verdict: not when it repeats the one standing; refused once it holds
    /// its limit.
    /// </summary>
    private static bool Admits(IReadOnlyList<DivergenceDecided> held, DivergenceVerdict verdict, int limit)
    {
        if (new DivergenceDecisions(held).Repeats(verdict))
        {
            return false;
        }

        return held.Count < limit ? true : throw new DivergenceDecisionsFullException(limit);
    }

    private static FollowedDivergenceViews.FollowedDivergence Seen(FollowedDivergenceViews.Followed team, DivergenceId reference) =>
        team.Find(reference) ?? throw new DivergenceNotFoundException(reference.Operation);
}
