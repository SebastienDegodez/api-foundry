using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// The pattern, one of the team space's now (<see cref="PathPatternNotFoundException"/> otherwise), corrected into a valid
/// pattern (<c>PathPatternInvalid</c>) of the same shape and with no generic name (<c>PathCorrectionInvalid</c>),
/// journaled with its decider and time; it applies to every call that follows (E2.12). A refused correction journals
/// nothing; nor does a correction of a pattern into itself, which changes nothing. Answers nothing: the caller reads the
/// patterns again with <see cref="ListPathPatternsUseCase"/>.
/// </summary>
public sealed class CorrectPathPatternUseCase
{
    private readonly PathDecisionRecorder recorder;

    public CorrectPathPatternUseCase(IPathPatternSources sources, IPathDecisionJournalGateway journal, TimeProvider clock)
    {
        recorder = new PathDecisionRecorder(sources, journal, clock);
    }

    public async Task HandleAsync(CorrectPathPatternCommand command, CancellationToken cancellationToken)
    {
        var now = await recorder.NowAsync(command.TeamSpaceId, cancellationToken);
        var proposed = PathDecisionRecorder.Listed(now, command.Proposed.Text).Pattern;
        var correction = PathDecisions.Correction(proposed, PathPattern.Parse(command.Corrected, NamingOrigin.Person()));
        if (correction is not null)
        {
            await recorder.RecordAsync(command.TeamSpaceId, now, correction, command.Decider, cancellationToken);
        }
    }
}
