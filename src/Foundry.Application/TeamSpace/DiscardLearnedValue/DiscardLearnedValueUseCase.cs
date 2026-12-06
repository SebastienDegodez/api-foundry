using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="DiscardLearnedValueCommand"/> (E4.2): only a value the team space's memory proposes is discarded
/// (<c>LearnedValueDiscarded</c>), after which it is never proposed again; any other, another team space's included, is
/// refused with <see cref="LearnedValueNotFoundException"/> and nothing is appended (§11 Isolation).
/// </summary>
public sealed class DiscardLearnedValueUseCase(IMemoryJournalGateway journal, ITeamFolderGateway folder)
{
    public void Handle(DiscardLearnedValueCommand command)
    {
        var promoted = new MemoryFiles(folder.ReadMemory(command.TeamSpaceId).ToValueList());
        var learned = LearnedValue.Named(command.Field, command.Value);
        var proposed = learned is not null && journal.Memory(command.TeamSpaceId).Proposal(learned, promoted) is not null
            ? learned
            : throw new LearnedValueNotFoundException(command.Field, command.Value);
        journal.Record(command.TeamSpaceId, MemoryEntry.Discarded(proposed), command.Author);
    }
}
