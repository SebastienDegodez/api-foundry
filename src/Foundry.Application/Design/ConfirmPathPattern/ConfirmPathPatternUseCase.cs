using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// The pattern, one of the team space's now, confirmed and journaled with its decider and time (E2.12); refused with
/// <see cref="PathPatternNotFoundException"/> otherwise, nothing journaled. A pattern already confirmed or corrected is
/// left as it is, nothing journaled. Answers nothing: the caller reads the patterns again with
/// <see cref="ListPathPatternsUseCase"/>.
/// </summary>
public sealed class ConfirmPathPatternUseCase
{
    private readonly PathDecisionRecorder recorder;

    public ConfirmPathPatternUseCase(IPathPatternSources sources, IPathDecisionJournalGateway journal, TimeProvider clock)
    {
        recorder = new PathDecisionRecorder(sources, journal, clock);
    }

    public async Task HandleAsync(ConfirmPathPatternCommand command, CancellationToken cancellationToken)
    {
        var now = await recorder.NowAsync(command.TeamSpaceId, cancellationToken);
        var listed = PathDecisionRecorder.Listed(now, command.Pattern.Text);
        var confirmation = PathDecisions.Confirmation(listed.Pattern, listed.Status);
        if (confirmation is not null)
        {
            await recorder.RecordAsync(command.TeamSpaceId, now, confirmation, command.Decider, cancellationToken);
        }
    }
}
