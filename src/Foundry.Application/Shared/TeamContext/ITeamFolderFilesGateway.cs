using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Port: reads the texts of the <c>.foundry/</c> folder of one team space for their edition (E5.3): the text of a
/// dictionary and of the configuration, and how a generation reads a dictionary text. Writes nothing: the folder changes
/// only through the pull request a person opens. No member has a default: defaults (a configuration never unreadable, no
/// memory, settings unread) would let an adapter that forgets one treat an unreadable <c>config.yaml</c> as absent,
/// where E4.3 wants an invalid threshold.
/// </summary>
public interface ITeamFolderFilesGateway
{
    /// <summary>The text of this dictionary of the team space; none when it is not one of its dictionaries.</summary>
    string? DictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary);

    /// <summary>The async twin of <see cref="DictionaryText"/>: the same text, read without blocking.</summary>
    ValueTask<string?> DictionaryTextAsync(TeamSpaceId teamSpaceId, DictionaryName dictionary, CancellationToken cancellationToken);

    /// <summary>
    /// The text of <c>.foundry/config.yaml</c>; none when the team space has none of its own to read (absent, not UTF-8
    /// text, or outside its folder). Not named <c>ConfigurationText</c>, so as not to read as the domain type
    /// <see cref="ConfigurationText"/>.
    /// </summary>
    string? ConfigurationTextOf(TeamSpaceId teamSpaceId);

    /// <summary>The async twin of <see cref="ConfigurationTextOf"/>: the same text, read without blocking.</summary>
    ValueTask<string?> ConfigurationTextOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>
    /// Whether the team space holds a <c>.foundry/config.yaml</c> that <see cref="ConfigurationTextOf"/> does not read: not
    /// UTF-8 text, or a link out of its folder. Such a file is not absent: what it would set is invalid (E4.3, E5.3).
    /// </summary>
    bool ConfigurationUnreadable(TeamSpaceId teamSpaceId);

    /// <summary>The async twin of <see cref="ConfigurationUnreadable"/>: the same answer, read without blocking.</summary>
    ValueTask<bool> ConfigurationUnreadableAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>This dictionary text read as a generation reads it; refused with <c>DictionaryNotReadable</c> when it cannot be.</summary>
    TeamDictionary ReadDictionary(DictionaryName dictionary, string text);

    /// <summary>The async twin of <see cref="ReadDictionary"/>: the same dictionary, read without blocking.</summary>
    ValueTask<TeamDictionary> ReadDictionaryAsync(DictionaryName dictionary, string text, CancellationToken cancellationToken);

    /// <summary>The text of this file of <c>.foundry/memory/</c> (E4.2); none when it is not one of the team space's memory files.</summary>
    string? MemoryText(TeamSpaceId teamSpaceId, DictionaryName file);

    /// <summary>The async twin of <see cref="MemoryText"/>: the same text, read without blocking.</summary>
    ValueTask<string?> MemoryTextAsync(TeamSpaceId teamSpaceId, DictionaryName file, CancellationToken cancellationToken);

    /// <summary>
    /// This configuration text read as Foundry reads <c>config.yaml</c> at run time (PRD §19, §10): the settings of the
    /// Settings screen, so that what the screen shows and what a revision writes are what the reception and the pull
    /// requests apply. A folder that cannot read it gives <see cref="ConfiguredSettings.Unread"/>.
    /// </summary>
    ConfiguredSettings ReadConfiguration(string text);

    /// <summary>The async twin of <see cref="ReadConfiguration"/>: the same settings, read without blocking.</summary>
    ValueTask<ConfiguredSettings> ReadConfigurationAsync(string text, CancellationToken cancellationToken);
}
