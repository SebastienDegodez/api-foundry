using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The reads of a team folder revision, each forwarded to the gateway that answers it. Owns no rule: the decisions are in
/// the Application revisions, which read through the port.
/// </summary>
internal sealed class TeamFolderRevisionSources(ITeamFolderFilesGateway files, ITeamFolderGateway folder, IMemoryJournalGateway journal)
    : ITeamFolderRevisionSources
{
    public ValueTask<string?> DictionaryTextAsync(TeamSpaceId teamSpaceId, DictionaryName dictionary, CancellationToken cancellationToken) =>
        files.DictionaryTextAsync(teamSpaceId, dictionary, cancellationToken);

    public ValueTask<string?> ConfigurationTextOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        files.ConfigurationTextOfAsync(teamSpaceId, cancellationToken);

    public ValueTask<TeamDictionary> ReadDictionaryAsync(DictionaryName dictionary, string text, CancellationToken cancellationToken) =>
        files.ReadDictionaryAsync(dictionary, text, cancellationToken);

    public ValueTask<string?> MemoryTextAsync(TeamSpaceId teamSpaceId, DictionaryName file, CancellationToken cancellationToken) =>
        files.MemoryTextAsync(teamSpaceId, file, cancellationToken);

    public ValueTask<ConfiguredSettings> ReadConfigurationAsync(string text, CancellationToken cancellationToken) =>
        files.ReadConfigurationAsync(text, cancellationToken);

    public ValueTask<IReadOnlyList<TeamDictionary>> ReadMemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        folder.ReadMemoryAsync(teamSpaceId, cancellationToken);

    public ValueTask<TeamMemory> MemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        journal.MemoryAsync(teamSpaceId, cancellationToken);
}
