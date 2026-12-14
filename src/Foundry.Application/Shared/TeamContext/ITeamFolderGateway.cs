using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Port: what the application reads of a team space's own folder (<c>.foundry</c>): its configuration, the names of its
/// dictionaries and their content, and its memory files (PRD §10). Read by the team space listing and by the open host
/// service of generations, hence in <c>Shared</c>.
/// </summary>
public interface ITeamFolderGateway
{
    TeamConfiguration Configuration(TeamSpaceId teamSpaceId);

    DictionaryNames Dictionaries(TeamSpaceId teamSpaceId);

    /// <summary>The dictionaries of the team space, in file-name order.</summary>
    IReadOnlyList<TeamDictionary> ReadDictionaries(TeamSpaceId teamSpaceId);

    /// <summary>
    /// The files of <c>.foundry/memory/</c>, in file-name order, read as YAML dictionaries are (E4.2); refused with
    /// <c>MemoryFileNotReadable</c> for one that cannot be. None for a folder that holds no memory.
    /// </summary>
    IReadOnlyList<TeamDictionary> ReadMemory(TeamSpaceId teamSpaceId) => [];

    /// <summary>
    /// The algorithms the team space's <c>config.yaml</c> switches off, under its key <c>disabledAlgorithms</c>, a YAML
    /// list written in flow or block style (E1.12). Nothing switched off for a folder that holds none, or whose file
    /// cannot be read.
    /// </summary>
    DisabledAlgorithms DisabledAlgorithms(TeamSpaceId teamSpaceId) => Foundry.Domain.SharedKernel.DisabledAlgorithms.None();

    /// <summary>The async twin of <see cref="TeamConfiguration"/>'s reading: <see cref="Configuration"/>, read without blocking.</summary>
    ValueTask<TeamConfiguration> ConfigurationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Dictionaries"/>: the same names, read without blocking.</summary>
    ValueTask<DictionaryNames> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="ReadDictionaries"/>: the same dictionaries, read without blocking.</summary>
    ValueTask<IReadOnlyList<TeamDictionary>> ReadDictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="ReadMemory"/>: the same memory files, read without blocking.</summary>
    ValueTask<IReadOnlyList<TeamDictionary>> ReadMemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="DisabledAlgorithms"/>: the same algorithms, read without blocking.</summary>
    ValueTask<Foundry.Domain.SharedKernel.DisabledAlgorithms> DisabledAlgorithmsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
