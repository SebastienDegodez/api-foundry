using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamMemoryScenarios;

/// <summary>
/// In-memory memory journal of the acceptance tests, one list of entries per team space. The journal kept on disk is proven
/// by the infrastructure tests.
/// </summary>
internal sealed class RecordedMemoryJournal : IMemoryJournalGateway
{

    public ValueTask RecordAsync(TeamSpaceId teamSpaceId, MemoryEntry entry, string author, CancellationToken cancellationToken)
    {
        Record(teamSpaceId, entry, author);
        return ValueTask.CompletedTask;
    }

    public ValueTask<TeamMemory> MemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(Memory(teamSpaceId));
    private readonly Dictionary<TeamSpaceId, List<MemoryEntry>> entries = [];
    private readonly List<string> authors = [];

    public void Record(TeamSpaceId teamSpaceId, MemoryEntry entry, string author)
    {
        if (!entries.TryGetValue(teamSpaceId, out var recorded))
        {
            recorded = entries[teamSpaceId] = [];
        }

        recorded.Add(entry);
        authors.Add(author);
    }

    /// <summary>The author of each entry, in the order they were recorded.</summary>
    public IReadOnlyList<string> Authors() => [.. authors];

    public TeamMemory Memory(TeamSpaceId teamSpaceId) =>
        new(entries.GetValueOrDefault(teamSpaceId)?.ToValueList() ?? []);
}
