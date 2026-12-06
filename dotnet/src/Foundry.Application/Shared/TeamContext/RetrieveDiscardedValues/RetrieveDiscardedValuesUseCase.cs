using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Open host service of Team context: the values the team space's memory journal keeps discarded for good, from the team
/// memory or from the traffic, as plain records, in journal order (E4.2, E4.7). Only this team space is read (§11 Isolation).
/// </summary>
public sealed class RetrieveDiscardedValuesUseCase(IMemoryJournalGateway journal)
{
    public IReadOnlyList<DiscardedValue> Retrieve(TeamSpaceId teamSpaceId) =>
        [.. journal.Memory(teamSpaceId).Discarded().Select(value => new DiscardedValue(value.Field.Name, value.Value.Text))];
}

/// <summary>A value discarded for good: its field and its value.</summary>
public sealed record DiscardedValue(string Field, string Value);
