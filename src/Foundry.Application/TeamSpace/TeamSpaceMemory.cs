using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceMemory"/>: the memory files and the journal entries of one team space, read
/// from its own folder and journal only (E4.2, §11 Isolation). No entry point: the downstream adapter of Proposal calls it
/// through the interface.
/// </summary>
public sealed class TeamSpaceMemory(ITeamFolderGateway teamFolder, IMemoryJournalGateway journal) : ITeamSpaceMemory
{
    public async ValueTask<IReadOnlyList<DictionaryValues>> FilesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        [.. (await teamFolder.ReadMemoryAsync(teamSpaceId, cancellationToken))
            .Select(file => new DictionaryValues(file.Name.Value, file.Field, [.. file.Values]))];

    public async ValueTask<IReadOnlyList<RememberedValue>> RememberedAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        [.. (await journal.MemoryAsync(teamSpaceId, cancellationToken)).Entries
            .Select(entry => new RememberedValue(
                entry.Value.Field.Name, entry.Value.Value.Text, entry.Verdict == MemoryVerdict.Discarded, entry.Proposal))];
}
