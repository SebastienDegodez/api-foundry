using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// The pattern, one of the team space's now, confirmed and journaled with its decider and time (E2.12); refused with
/// <see cref="PathPatternNotFoundException"/> otherwise, nothing journaled. A pattern already confirmed or corrected is
/// answered as it is, nothing journaled.
/// </summary>
public sealed class ConfirmPathPatternUseCase
{
    private readonly PathDecisionRecorder recorder;

    public ConfirmPathPatternUseCase(ListPathPatternsUseCase patterns, IPathDecisionJournalGateway journal, TimeProvider clock)
    {
        recorder = new PathDecisionRecorder(patterns, journal, clock);
    }

    public PathPatternListViewModel Handle(ConfirmPathPatternCommand command)
    {
        var now = recorder.Now(command.TeamSpaceId);
        var listed = PathDecisionRecorder.Listed(now, command.Pattern);
        return listed.Status != PatternStatus.Proposed
            ? now
            : recorder.Record(command.TeamSpaceId, now, new PathConfirmation(listed.Pattern), command.Decider);
    }
}
