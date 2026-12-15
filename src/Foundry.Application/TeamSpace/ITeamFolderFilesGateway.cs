using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Port: reads the texts of the <c>.foundry/</c> folder of one team space for their edition (E5.3): the text of a
/// dictionary and of the configuration, and how a generation reads a dictionary text. Writes nothing: the folder changes
/// only through the pull request a person opens. No member has a default: defaults (a configuration never unreadable, no
/// memory, settings unread) would let an adapter that forgets one treat an unreadable <c>config.yaml</c> as absent,
/// where E4.3 wants an invalid threshold.
/// </summary>
public interface ITeamFolderFilesGateway
{
    /// <summary>The text, read without blocking.</summary>
    ValueTask<string?> DictionaryTextAsync(TeamSpaceId teamSpaceId, DictionaryName dictionary, CancellationToken cancellationToken);

    /// <summary>The text, read without blocking.</summary>
    ValueTask<string?> ConfigurationTextOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The answer, read without blocking.</summary>
    ValueTask<bool> ConfigurationUnreadableAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The dictionary, read without blocking.</summary>
    ValueTask<TeamDictionary> ReadDictionaryAsync(DictionaryName dictionary, string text, CancellationToken cancellationToken);

    /// <summary>The text, read without blocking.</summary>
    ValueTask<string?> MemoryTextAsync(TeamSpaceId teamSpaceId, DictionaryName file, CancellationToken cancellationToken);

    /// <summary>The settings, read without blocking.</summary>
    ValueTask<ConfiguredSettings> ReadConfigurationAsync(string text, CancellationToken cancellationToken);
}
