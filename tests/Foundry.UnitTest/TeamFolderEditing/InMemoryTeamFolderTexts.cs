using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.UnitTest.TeamFolderEditing;

/// <summary>
/// In-memory team folders of the acceptance tests, as texts (internal gateway, in-memory by policy): each team space's
/// dictionaries and configuration file. A dictionary text is read as one CSV column, its first non-blank line the field;
/// the real CSV and YAML reader is proven by the infrastructure tests.
/// </summary>
internal sealed class InMemoryTeamFolderTexts : ITeamFolderGateway, ITeamFolderFilesGateway
{
    public ValueTask<global::Foundry.Domain.SharedKernel.DisabledAlgorithms> DisabledAlgorithmsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(global::Foundry.Domain.SharedKernel.DisabledAlgorithms.None());

    public ValueTask<IReadOnlyList<TeamDictionary>> ReadMemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<TeamDictionary>>([]);

    private readonly Dictionary<TeamSpaceId, SortedDictionary<string, string>> dictionaries = [];
    private readonly Dictionary<TeamSpaceId, string> configurations = [];

    public void Dictionary(TeamSpaceId teamSpaceId, string name, string text)
    {
        if (!dictionaries.TryGetValue(teamSpaceId, out var texts))
        {
            texts = dictionaries[teamSpaceId] = new SortedDictionary<string, string>(StringComparer.Ordinal);
        }

        texts[name] = text;
    }

    public void Configure(TeamSpaceId teamSpaceId, string text) => configurations[teamSpaceId] = text;

    public ValueTask<TeamConfiguration> ConfigurationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Configuration(teamSpaceId));

    public TeamConfiguration Configuration(TeamSpaceId teamSpaceId) => new((Seed?)null, new PullRequestLanguage("fr"));

    public ValueTask<DictionaryNames> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Dictionaries(teamSpaceId));

    public DictionaryNames Dictionaries(TeamSpaceId teamSpaceId) => new(Texts(teamSpaceId).Keys.Select(name => new DictionaryName(name)));

    public ValueTask<IReadOnlyList<TeamDictionary>> ReadDictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ReadDictionaries(teamSpaceId));

    public IReadOnlyList<TeamDictionary> ReadDictionaries(TeamSpaceId teamSpaceId) =>
        [.. Texts(teamSpaceId).Select(entry => ReadDictionary(new DictionaryName(entry.Key), entry.Value))];

    public ValueTask<string?> DictionaryTextAsync(TeamSpaceId teamSpaceId, DictionaryName dictionary, CancellationToken cancellationToken) =>
        ValueTask.FromResult(DictionaryText(teamSpaceId, dictionary));

    public string? DictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) => Texts(teamSpaceId).GetValueOrDefault(dictionary.Value);

    public ValueTask<string?> ConfigurationTextOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ConfigurationTextOf(teamSpaceId));

    public string? ConfigurationTextOf(TeamSpaceId teamSpaceId) => configurations.GetValueOrDefault(teamSpaceId);

    public ValueTask<TeamDictionary> ReadDictionaryAsync(DictionaryName dictionary, string text, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ReadDictionary(dictionary, text));

    public TeamDictionary ReadDictionary(DictionaryName dictionary, string text)
    {
        var lines = PlainText.Lines(text).Select(line => line.Trim()).Where(line => line.Length > 0).ToList();
        if (lines.Count == 0)
        {
            throw new DictionaryNotReadableException(dictionary);
        }

        return new TeamDictionary(dictionary, lines[0], lines[1..]);
    }

    private IReadOnlyDictionary<string, string> Texts(TeamSpaceId teamSpaceId) =>
        dictionaries.TryGetValue(teamSpaceId, out var texts) ? texts : new Dictionary<string, string>();

    /// <summary>A configuration this double holds is never unreadable.</summary>
    public ValueTask<bool> ConfigurationUnreadableAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ConfigurationUnreadable(teamSpaceId));

    public bool ConfigurationUnreadable(TeamSpaceId teamSpaceId) => false;

    /// <summary>No memory file.</summary>
    public ValueTask<string?> MemoryTextAsync(TeamSpaceId teamSpaceId, DictionaryName file, CancellationToken cancellationToken) =>
        ValueTask.FromResult(MemoryText(teamSpaceId, file));

    public string? MemoryText(TeamSpaceId teamSpaceId, DictionaryName file) => null;

    /// <summary>The settings are not read.</summary>
    public ValueTask<ConfiguredSettings> ReadConfigurationAsync(string text, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ReadConfiguration(text));

    public ConfiguredSettings ReadConfiguration(string text) => ConfiguredSettings.Unread();
}
