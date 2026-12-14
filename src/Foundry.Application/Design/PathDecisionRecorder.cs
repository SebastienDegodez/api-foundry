using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// What both path decisions do (E2.12): find the pattern among the team space's patterns now
/// (<see cref="PathPatternNotFoundException"/> otherwise), journal the decision with its decider and time, at most
/// <see cref="Limit"/> per team space (<see cref="PathDecisionsFullException"/> after).
/// </summary>
internal sealed class PathDecisionRecorder(IPathPatternSources sources, IPathDecisionJournalGateway journal, TimeProvider clock)
{
    /// <summary>The path decisions a team space keeps at most.</summary>
    internal const int Limit = 10_000;

    internal async ValueTask<PathPatternListViewModel> NowAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        await PathReads.Of(sources, journal).ListedAsync(teamSpaceId, cancellationToken);

    internal static ObservedPathPattern Listed(PathPatternListViewModel now, string pattern) =>
        now.Find(pattern) ?? throw new PathPatternNotFoundException(pattern);

    internal async ValueTask RecordAsync(
        TeamSpaceId teamSpaceId, PathPatternListViewModel now, IPathDecision decision, Decider decider, CancellationToken cancellationToken)
    {
        if (now.Decisions.Count >= Limit)
        {
            throw new PathDecisionsFullException(Limit);
        }
        await journal.RecordAsync(teamSpaceId, new PathPatternDecided(decision, new PathDecisionStamp(decider, clock.GetUtcNow())), cancellationToken);
    }
}
