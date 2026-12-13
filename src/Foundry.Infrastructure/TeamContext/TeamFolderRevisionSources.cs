using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The reads of a team folder revision, each forwarded to the gateway that answers it. Owns no rule: the decisions are in
/// the Application revisions, which read through the port.
/// </summary>
internal sealed class TeamFolderRevisionSources(ITeamFolderFilesGateway files, ITeamFolderGateway folder, IMemoryJournalGateway journal)
    : ITeamFolderRevisionSources
{
    public string? DictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) => files.DictionaryText(teamSpaceId, dictionary);

    public string? ConfigurationTextOf(TeamSpaceId teamSpaceId) => files.ConfigurationTextOf(teamSpaceId);

    public TeamDictionary ReadDictionary(DictionaryName dictionary, string text) => files.ReadDictionary(dictionary, text);

    public string? MemoryText(TeamSpaceId teamSpaceId, DictionaryName file) => files.MemoryText(teamSpaceId, file);

    public ConfiguredSettings ReadConfiguration(string text) => files.ReadConfiguration(text);

    public IReadOnlyList<TeamDictionary> ReadMemory(TeamSpaceId teamSpaceId) => folder.ReadMemory(teamSpaceId);

    public TeamMemory Memory(TeamSpaceId teamSpaceId) => journal.Memory(teamSpaceId);
}
