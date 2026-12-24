using Foundry.Application.Shared;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Open host service of Team context (E4.7): appends <c>LearnedValueDiscarded</c> to the team space's memory journal, after
/// which neither the team memory nor the traffic proposes that value for that field. Its caller, Test design, discards only
/// a value it proposes; a field or a value out of the bounds of the memory is refused with
/// <see cref="LearnedValueNotFoundException"/>. Only a user who may change the team space discards (A2.2).
/// </summary>
public sealed class DiscardTeamValueUseCase(IMemoryJournalGateway journal, IUserAuthorization user)
{
    public async Task HandleAsync(DiscardTeamValueCommand command, CancellationToken cancellationToken)
    {
        user.RequireChange(command.TeamSpaceId);
        var discarded = LearnedValue.Named(command.Field, command.Value) ?? throw new LearnedValueNotFoundException(command.Field, command.Value);
        await journal.RecordAsync(command.TeamSpaceId, MemoryEntry.Discarded(discarded), command.Author, cancellationToken);
    }
}
