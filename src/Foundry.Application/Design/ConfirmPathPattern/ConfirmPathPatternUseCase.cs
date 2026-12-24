using Foundry.Application.Shared;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// The pattern, one of the team space's now, confirmed and journaled with its decider and time (E2.12), by a user who
/// may change the traffic of the team space (<see cref="TrafficChangeMissingException"/> otherwise, A2.2); refused with
/// <see cref="PathPatternNotFoundException"/> otherwise, nothing journaled. A pattern already confirmed or corrected is
/// left as it is, nothing journaled. Answers nothing: the caller reads the patterns again with
/// <see cref="ListPathPatternsUseCase"/>.
/// </summary>
public sealed class ConfirmPathPatternUseCase(IPathPatternSources sources, IPathDecisionJournalGateway journal, TimeProvider clock, IUserAuthorization user)
{
    public async Task HandleAsync(ConfirmPathPatternCommand command, CancellationToken cancellationToken)
    {
        user.RequireTrafficChange(command.TeamSpaceId);
        var now = await PathReads.Of(sources, journal).ListedAsync(command.TeamSpaceId, cancellationToken);
        var listed = now.Find(command.Pattern.Text) ?? throw new PathPatternNotFoundException(command.Pattern.Text);
        var confirmation = PathDecisions.Confirmation(listed.Pattern, listed.Status);
        if (confirmation is not null)
        {
            var decided = PathDecisions.Kept(now.Decisions.Count, confirmation, new PathDecisionStamp(command.Decider, clock.GetUtcNow()));
            using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
            await journal.RecordAsync(command.TeamSpaceId, decided, budget.Token);
        }
    }
}
