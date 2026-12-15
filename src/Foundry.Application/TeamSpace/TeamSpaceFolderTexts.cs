using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceFolderTexts"/>: the texts of one team space's own <c>.foundry/</c> folder,
/// each forwarded to its files gateway, the dictionaries translated into plain records (§11 Isolation). No entry point: the
/// downstream adapter of Proposal calls it through the interface.
/// </summary>
public sealed class TeamSpaceFolderTexts(ITeamFolderFilesGateway files) : ITeamSpaceFolderTexts
{
    public ValueTask<string?> DictionaryTextAsync(TeamSpaceId teamSpaceId, string dictionary, CancellationToken cancellationToken) =>
        files.DictionaryTextAsync(teamSpaceId, new DictionaryName(dictionary), cancellationToken);

    public ValueTask<string?> ConfigurationTextOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        files.ConfigurationTextOfAsync(teamSpaceId, cancellationToken);

    public async ValueTask<DictionaryValues> ReadDictionaryAsync(string dictionary, string text, CancellationToken cancellationToken)
    {
        var read = await files.ReadDictionaryAsync(new DictionaryName(dictionary), text, cancellationToken);
        return new DictionaryValues(read.Name.Value, read.Field, [.. read.Values]);
    }

    public ValueTask<string?> MemoryTextAsync(TeamSpaceId teamSpaceId, string file, CancellationToken cancellationToken) =>
        files.MemoryTextAsync(teamSpaceId, new DictionaryName(file), cancellationToken);

    public ValueTask<ConfiguredSettings> ReadConfigurationAsync(string text, CancellationToken cancellationToken) =>
        files.ReadConfigurationAsync(text, cancellationToken);
}
