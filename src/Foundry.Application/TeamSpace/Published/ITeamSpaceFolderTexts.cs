using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of Team context's folder texts (E5.3): the text of a dictionary, of the configuration and of a
/// memory file of a team space's <c>.foundry/</c> folder, and how a generation reads a dictionary text or a configuration
/// text, as plain records, for the pull request that revises the folder. Writes nothing. Implemented by TeamSpaceFolderTexts
/// of Team context.
/// </summary>
public interface ITeamSpaceFolderTexts
{
    /// <summary>The text of this dictionary file, or null when absent, read without blocking.</summary>
    ValueTask<string?> DictionaryTextAsync(TeamSpaceId teamSpaceId, string dictionary, CancellationToken cancellationToken);

    /// <summary>The text of <c>config.yaml</c>, or null when absent, read without blocking.</summary>
    ValueTask<string?> ConfigurationTextOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>This dictionary text as a generation reads it, read without blocking.</summary>
    ValueTask<DictionaryValues> ReadDictionaryAsync(string dictionary, string text, CancellationToken cancellationToken);

    /// <summary>The text of this memory file, or null when absent, read without blocking.</summary>
    ValueTask<string?> MemoryTextAsync(TeamSpaceId teamSpaceId, string file, CancellationToken cancellationToken);

    /// <summary>This configuration text as Foundry reads it at run time, read without blocking.</summary>
    ValueTask<ConfiguredSettings> ReadConfigurationAsync(string text, CancellationToken cancellationToken);
}
