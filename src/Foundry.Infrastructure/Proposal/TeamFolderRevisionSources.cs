using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The reads of a team folder revision, each forwarded to the source that answers it: the texts of the folder to the published
/// folder texts of Team context, the memory files and the memory journal to the published memory of Team context; it
/// translates their records into the dictionaries and the memory the revision reads. Owns no rule: the decisions are in the Application revisions, which read through the port.
/// </summary>
internal sealed class TeamFolderRevisionSources(ITeamSpaceFolderTexts files, ITeamSpaceMemory memory) : ITeamFolderRevisionSources
{
    public ValueTask<string?> DictionaryTextAsync(TeamSpaceId teamSpaceId, DictionaryName dictionary, CancellationToken cancellationToken) =>
        files.DictionaryTextAsync(teamSpaceId, dictionary.Value, cancellationToken);

    public ValueTask<string?> ConfigurationTextOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        files.ConfigurationTextOfAsync(teamSpaceId, cancellationToken);

    public async ValueTask<TeamDictionary> ReadDictionaryAsync(DictionaryName dictionary, string text, CancellationToken cancellationToken) =>
        Dictionary(await files.ReadDictionaryAsync(dictionary.Value, text, cancellationToken));

    public ValueTask<string?> MemoryTextAsync(TeamSpaceId teamSpaceId, DictionaryName file, CancellationToken cancellationToken) =>
        files.MemoryTextAsync(teamSpaceId, file.Value, cancellationToken);

    public ValueTask<ConfiguredSettings> ReadConfigurationAsync(string text, CancellationToken cancellationToken) =>
        files.ReadConfigurationAsync(text, cancellationToken);

    public async ValueTask<IReadOnlyList<TeamDictionary>> ReadMemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        [.. (await memory.FilesAsync(teamSpaceId, cancellationToken))
            .Select(Dictionary)];

    private static TeamDictionary Dictionary(DictionaryValues file) => new(new DictionaryName(file.Name), file.Field, file.Values);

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
