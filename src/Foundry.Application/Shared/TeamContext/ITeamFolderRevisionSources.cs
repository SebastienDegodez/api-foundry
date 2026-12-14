using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Port: what a revision of a team space's <c>.foundry</c> folder reads (E5.3, E4.2): the text of a dictionary, of the
/// configuration and of a memory file, how a generation reads a dictionary text or a configuration text, the memory files
/// and the team's memory. Each read has an async twin, with a <see cref="CancellationToken"/> last, that an async use case
/// awaits; the synchronous members stay for the callers that are synchronous. The adapter forwards each read and owns no
/// rule: <see cref="TeamFolderRevisions"/> decides from what is read, in the order it reads them.
/// </summary>
public interface ITeamFolderRevisionSources
{
    /// <summary>The text of this dictionary of the team space; none when it is not one of its dictionaries.</summary>
    string? DictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary);

    /// <summary>The text of <c>.foundry/config.yaml</c>; none when the team space has none of its own to read.</summary>
    string? ConfigurationTextOf(TeamSpaceId teamSpaceId);

    /// <summary>This dictionary text read as a generation reads it; throws <c>DictionaryNotReadable</c> when it cannot be.</summary>
    TeamDictionary ReadDictionary(DictionaryName dictionary, string text);

    /// <summary>The text of this file of <c>.foundry/memory/</c>; none when it is not one of the team space's memory files.</summary>
    string? MemoryText(TeamSpaceId teamSpaceId, DictionaryName file);

    /// <summary>The configuration text read as Foundry reads <c>config.yaml</c> at run time (PRD §19, §10).</summary>
    ConfiguredSettings ReadConfiguration(string text);

    /// <summary>The files of <c>.foundry/memory/</c>, in file-name order, as YAML dictionaries (E4.2).</summary>
    IReadOnlyList<TeamDictionary> ReadMemory(TeamSpaceId teamSpaceId);

    /// <summary>The memory the team space's journal keeps (E4.2).</summary>
    TeamMemory Memory(TeamSpaceId teamSpaceId);

    /// <summary>The async twin of <see cref="DictionaryText"/>.</summary>
    ValueTask<string?> DictionaryTextAsync(TeamSpaceId teamSpaceId, DictionaryName dictionary, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="ConfigurationTextOf"/>.</summary>
    ValueTask<string?> ConfigurationTextOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="ReadDictionary"/>.</summary>
    ValueTask<TeamDictionary> ReadDictionaryAsync(DictionaryName dictionary, string text, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="MemoryText"/>.</summary>
    ValueTask<string?> MemoryTextAsync(TeamSpaceId teamSpaceId, DictionaryName file, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="ReadConfiguration"/>.</summary>
    ValueTask<ConfiguredSettings> ReadConfigurationAsync(string text, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="ReadMemory"/>.</summary>
    ValueTask<IReadOnlyList<TeamDictionary>> ReadMemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Memory"/>.</summary>
    ValueTask<TeamMemory> MemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
