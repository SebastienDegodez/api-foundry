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
    /// <summary>The configuration of the team folder, read without blocking.</summary>
    ValueTask<TeamConfiguration> ConfigurationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The names, read without blocking.</summary>
    ValueTask<DictionaryNames> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The dictionaries, read without blocking.</summary>
    ValueTask<IReadOnlyList<TeamDictionary>> ReadDictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The memory files, read without blocking.</summary>
    ValueTask<IReadOnlyList<TeamDictionary>> ReadMemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The algorithms, read without blocking.</summary>
    ValueTask<Foundry.Domain.SharedKernel.DisabledAlgorithms> DisabledAlgorithmsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
