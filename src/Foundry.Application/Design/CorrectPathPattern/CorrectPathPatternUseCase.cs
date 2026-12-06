using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// The pattern, one of the team space's now (<see cref="PathPatternNotFoundException"/> otherwise), corrected into a valid
/// pattern (<c>PathPatternInvalid</c>) of the same shape and with no generic name (<c>PathCorrectionInvalid</c>),
/// journaled with its decider and time; it applies to every call that follows (E2.12). A refused correction journals
/// nothing; nor does a correction of a pattern into itself, answered as it is.
/// </summary>
public sealed class CorrectPathPatternUseCase
{
    private readonly PathDecisionRecorder recorder;

    public CorrectPathPatternUseCase(ListPathPatternsUseCase patterns, IPathDecisionJournalGateway journal, TimeProvider clock)
    {
        recorder = new PathDecisionRecorder(patterns, journal, clock);
    }

    public PathPatternListViewModel Handle(CorrectPathPatternCommand command)
    {
        var now = recorder.Now(command.TeamSpaceId);
        var proposed = PathDecisionRecorder.Listed(now, command.Proposed).Pattern;
        var correction = new PathCorrection(proposed, PathPattern.Parse(command.Corrected, NamingOrigin.Person()));
        return correction.Corrected.Text() == proposed.Text()
            ? now
            : recorder.Record(command.TeamSpaceId, now, correction, command.Decider);
    }
}
