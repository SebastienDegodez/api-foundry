using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Published query: the values the team space's memory journal keeps discarded for good, from the team memory or from the
/// traffic, as plain records, in journal order (E4.2, E4.7). Only the caller's team space is read (§11 Isolation).
/// </summary>
public sealed class RetrieveDiscardedValuesUseCase(IMemoryJournalGateway journal)
{
    public IReadOnlyList<DiscardedValue> Retrieve(TeamSpaceId teamSpaceId) =>
        [.. journal.Memory(teamSpaceId).Discarded().Select(value => new DiscardedValue(value.Field.Name, value.Value.Text))];
}
