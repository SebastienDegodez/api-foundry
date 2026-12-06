using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// Stands for the memory journal of each team space (Java's <c>FileMemoryJournal</c>, not ported yet). Since nothing can
/// be recorded on this host, every team space remembers nothing: no confirmation, no discard. Fails closed on a write: a
/// discard is <see cref="AdapterNotPortedException"/> (501), never dropped silently.
/// </summary>
public sealed class PendingMemoryJournal : IMemoryJournalGateway
{
    public void Record(TeamSpaceId teamSpaceId, MemoryEntry entry, string author) => throw new AdapterNotPortedException("memory journal");

    public TeamMemory Memory(TeamSpaceId teamSpaceId) => new([]);
}
