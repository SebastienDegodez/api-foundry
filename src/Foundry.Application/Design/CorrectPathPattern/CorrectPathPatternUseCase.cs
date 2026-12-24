using Foundry.Application.Shared;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// The pattern, one of the team space's now (<see cref="PathPatternNotFoundException"/> otherwise), corrected into a valid
/// pattern (<c>PathPatternInvalid</c>) of the same shape and with no generic name (<c>PathCorrectionInvalid</c>),
/// journaled with its decider and time; it applies to every call that follows (E2.12). The user must be one who may change
/// the traffic of the team space (<see cref="TrafficChangeMissingException"/> otherwise, A2.2). A refused correction journals
/// nothing; nor does a correction of a pattern into itself, which changes nothing. Answers nothing: the caller reads the
/// patterns again with <see cref="ListPathPatternsUseCase"/>.
/// </summary>
public sealed class CorrectPathPatternUseCase(IPathPatternSources sources, IPathDecisionJournalGateway journal, TimeProvider clock, IUserAuthorization user)
{
    public async Task HandleAsync(CorrectPathPatternCommand command, CancellationToken cancellationToken)
    {
        user.RequireTrafficChange(command.TeamSpaceId);
        var now = await PathReads.Of(sources, journal).ListedAsync(command.TeamSpaceId, cancellationToken);
        var proposed = (now.Find(command.Proposed.Text) ?? throw new PathPatternNotFoundException(command.Proposed.Text)).Pattern;
        var correction = PathDecisions.Correction(proposed, PathPattern.Parse(command.Corrected, NamingOrigin.Person()));
        if (correction is not null)
        {
            var decided = PathDecisions.Kept(now.Decisions.Count, correction, new PathDecisionStamp(command.Decider, clock.GetUtcNow()));
            using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
            await journal.RecordAsync(command.TeamSpaceId, decided, budget.Token);
        }
    }
}
