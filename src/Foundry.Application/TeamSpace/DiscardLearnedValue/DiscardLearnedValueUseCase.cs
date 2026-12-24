using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="DiscardLearnedValueCommand"/> (E4.2): only a value the team space's memory proposes is discarded
/// (<c>LearnedValueDiscarded</c>), after which it is never proposed again; any other, another team space's included, is
/// refused with <see cref="LearnedValueNotFoundException"/> and nothing is appended (§11 Isolation). Only a user who may change the
/// team space discards (A2.2).
/// </summary>
public sealed class DiscardLearnedValueUseCase(IMemoryJournalGateway journal, ITeamFolderGateway folder, IUserAuthorization user)
{
    public async Task HandleAsync(DiscardLearnedValueCommand command, CancellationToken cancellationToken)
    {
        user.RequireChange(command.TeamSpaceId);
        var promoted = new MemoryFiles((await folder.ReadMemoryAsync(command.TeamSpaceId, cancellationToken)).ToValueList());
        var learned = LearnedValue.Named(command.Field, command.Value);
        var proposed = learned is not null && (await journal.MemoryAsync(command.TeamSpaceId, cancellationToken)).Proposal(learned, promoted) is not null
            ? learned
            : throw new LearnedValueNotFoundException(command.Field, command.Value);
        await journal.RecordAsync(command.TeamSpaceId, MemoryEntry.Discarded(proposed), command.Author, cancellationToken);
    }
}
