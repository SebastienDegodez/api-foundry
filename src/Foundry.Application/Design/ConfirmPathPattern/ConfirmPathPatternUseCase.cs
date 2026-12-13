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

    public ConfirmPathPatternUseCase(IPathPatternSources sources, IPathDecisionJournalGateway journal, TimeProvider clock)
    {
        recorder = new PathDecisionRecorder(sources, journal, clock);
    }

    public PathPatternListViewModel Handle(ConfirmPathPatternCommand command)
    {
        var now = recorder.Now(command.TeamSpaceId);
        var listed = PathDecisionRecorder.Listed(now, command.Pattern);
        var confirmation = PathDecisions.Confirmation(listed.Pattern, listed.Status);
        return confirmation is null
            ? now
            : recorder.Record(command.TeamSpaceId, now, confirmation, command.Decider);
    }
}
