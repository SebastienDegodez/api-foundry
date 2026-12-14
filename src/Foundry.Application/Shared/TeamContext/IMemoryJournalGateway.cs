using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Port: the memory journal of each team space (E4.2, PRD H1): « Remember this confirmation or this discard of a learned
/// value, by whom; what does this team space remember? » Kept by Foundry, never in the team's repository; a team space
/// reads only its own (§11 Isolation).
/// </summary>
public interface IMemoryJournalGateway
{
    /// <summary>The entry, written without blocking.</summary>
    ValueTask RecordAsync(TeamSpaceId teamSpaceId, MemoryEntry entry, string author, CancellationToken cancellationToken);

    /// <summary>The memory, read without blocking.</summary>
    ValueTask<TeamMemory> MemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The journal of an instance that keeps no memory: it remembers nothing.</summary>
    static IMemoryJournalGateway None() => new NoMemory();

    private sealed class NoMemory : IMemoryJournalGateway
    {
        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, MemoryEntry entry, string author, CancellationToken cancellationToken) => ValueTask.CompletedTask;

        public ValueTask<TeamMemory> MemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(new TeamMemory([]));
    }
}
