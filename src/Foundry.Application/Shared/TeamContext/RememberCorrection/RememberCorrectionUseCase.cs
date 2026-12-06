using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Handles <see cref="RememberCorrectionCommand"/> for Proposal and decision, once a correction is journaled and committed
/// (E4.2, PRD H1): the corrected value is one more confirmation of its field in the team space's memory journal
/// (<c>LearnedValueConfirmed</c>). A correction that teaches nothing (a credential field, a masked or secret value, a
/// structure, a path or value out of bounds) or a value the team discarded appends nothing, and never refuses the
/// correction.
/// </summary>
public sealed class RememberCorrectionUseCase(IMemoryJournalGateway journal)
{
    public void Remember(RememberCorrectionCommand command)
    {
        var learned = LearnedValue.Corrected(command.Path, command.Value);
        var confirmed = learned is null ? null : journal.Memory(command.TeamSpaceId).Confirm(learned, command.Proposal);
        if (confirmed is not null)
        {
            journal.Record(command.TeamSpaceId, confirmed, command.Author);
        }
    }
}
