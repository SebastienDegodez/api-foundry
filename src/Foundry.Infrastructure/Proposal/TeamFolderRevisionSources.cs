using Foundry.Application.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The reads of a team folder revision, each forwarded to the source that answers it: the texts of the folder to its files
/// gateway, the memory files and the memory journal to the published memory of Team context, whose records it translates
/// into the memory the revision reads. Owns no rule: the decisions are in the Application revisions, which read through the port.
/// </summary>
internal sealed class TeamFolderRevisionSources(ITeamFolderFilesGateway files, ITeamSpaceMemory memory) : ITeamFolderRevisionSources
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

    public async ValueTask<IReadOnlyList<TeamDictionary>> ReadMemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        [.. (await memory.FilesAsync(teamSpaceId, cancellationToken))
            .Select(file => new TeamDictionary(new DictionaryName(file.Name), file.Field, file.Values))];

    public async ValueTask<TeamMemory> MemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        new((await memory.RememberedAsync(teamSpaceId, cancellationToken))
            .Select(Entry)
            .OfType<MemoryEntry>()
            .ToValueList());

    private static MemoryEntry? Entry(RememberedValue remembered) =>
        LearnedValue.Named(remembered.Field, remembered.Value) is { } value
            ? remembered.Discarded ? MemoryEntry.Discarded(value) : MemoryEntry.Confirmed(value, remembered.Proposal)
            : null;
}
