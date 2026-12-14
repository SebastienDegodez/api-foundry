using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceDiscards"/>: the values a team space's memory journal keeps discarded for good,
/// read from its own journal only (E4.2, E4.7, §11 Isolation). No entry point: the downstream adapter of Test design calls it
/// through the interface.
/// </summary>
public sealed class TeamSpaceDiscards(IMemoryJournalGateway journal) : ITeamSpaceDiscards
{
    public IReadOnlyList<DiscardedValue> DiscardedOf(TeamSpaceId teamSpaceId) => Discarded(journal.Memory(teamSpaceId));

    public async ValueTask<IReadOnlyList<DiscardedValue>> DiscardedOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        Discarded(await journal.MemoryAsync(teamSpaceId, cancellationToken));

    private static IReadOnlyList<DiscardedValue> Discarded(TeamMemory memory) =>
        [.. memory.Discarded().Select(value => new DiscardedValue(value.Field.Name, value.Value.Text))];
}
