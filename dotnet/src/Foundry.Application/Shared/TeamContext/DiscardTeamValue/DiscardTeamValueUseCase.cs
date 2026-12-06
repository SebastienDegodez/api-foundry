using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Handles <see cref="DiscardTeamValueCommand"/> (E4.7): appends <c>LearnedValueDiscarded</c> to the team space's memory
/// journal, after which neither the team memory nor the traffic proposes that value for that field. The caller, Test
/// design, discards only a value it proposes; a field or a value out of the bounds of the memory is refused with
/// <see cref="LearnedValueNotFoundException"/> and nothing is appended.
/// </summary>
public sealed class DiscardTeamValueUseCase(IMemoryJournalGateway journal)
{
    public void Handle(DiscardTeamValueCommand command)
    {
        var discarded = LearnedValue.Named(command.Field, command.Value)
            ?? throw new LearnedValueNotFoundException(command.Field, command.Value);
        journal.Record(command.TeamSpaceId, MemoryEntry.Discarded(discarded), command.Author);
    }
}
