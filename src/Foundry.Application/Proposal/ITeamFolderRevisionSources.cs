using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: what a revision of a team space's <c>.foundry</c> folder reads (E5.3, E4.2): the text of a dictionary, of the
/// configuration and of a memory file, how a generation reads a dictionary text or a configuration text, the memory files
/// and the team's memory. Each read is async, with a <see cref="CancellationToken"/> last. The adapter forwards each read and owns no
/// rule: <see cref="TeamFolderRevisions"/> decides from what is read, in the order it reads them.
/// </summary>
public interface ITeamFolderRevisionSources
{
    /// <summary>Read without blocking.</summary>
    ValueTask<string?> DictionaryTextAsync(TeamSpaceId teamSpaceId, DictionaryName dictionary, CancellationToken cancellationToken);

    /// <summary>Read without blocking.</summary>
    ValueTask<string?> ConfigurationTextOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Read without blocking.</summary>
    ValueTask<TeamDictionary> ReadDictionaryAsync(DictionaryName dictionary, string text, CancellationToken cancellationToken);

    /// <summary>Read without blocking.</summary>
    ValueTask<string?> MemoryTextAsync(TeamSpaceId teamSpaceId, DictionaryName file, CancellationToken cancellationToken);

    /// <summary>Read without blocking.</summary>
    ValueTask<ConfiguredSettings> ReadConfigurationAsync(string text, CancellationToken cancellationToken);

    /// <summary>Read without blocking.</summary>
    ValueTask<IReadOnlyList<TeamDictionary>> ReadMemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Read without blocking.</summary>
    ValueTask<TeamMemory> MemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
